// An enemy's painted pictures and their sway, for the battle's field (#772). FieldView owns the figure and its beats;
// this holds which picture a pose wears and moves the standing one a little (Depiction.FigureSway).
//
// The pictures are the Sprites in Resources/Characters/<art id>/ (Depiction.CharacterArt). Without chr_<id>_idle_stand
// the enemy has no picture and keeps its vector silhouette.
using System;
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    /// <summary>The pictures of one art id; a pose without its own shows the standing one.</summary>
    internal sealed class FigurePictures
    {
        private static readonly Dictionary<string, FigurePictures> Loaded = new Dictionary<string, FigurePictures>(StringComparer.Ordinal);

        private readonly Dictionary<string, Sprite> _byName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly string[] _poses = new string[4];

        public readonly string Id;
        public readonly SwaySpec Sway;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Loaded.Clear();

        private FigurePictures(string id)
        {
            Id = id;
            Sway = FigureSway.Of(id);
            foreach (Sprite s in Resources.LoadAll<Sprite>(CharacterArt.ResourceFolder(id))) _byName[s.name] = s;
            foreach (FigurePose pose in new[] { FigurePose.Idle, FigurePose.Act, FigurePose.Hit, FigurePose.Down })
                _poses[(int)pose] = CharacterArt.Pick(_byName.Keys, id, pose);
        }

        /// <summary>The pictures of <paramref name="artId"/>, or null when it has no standing one. Misses are kept too.</summary>
        public static FigurePictures Of(string artId)
        {
            if (string.IsNullOrEmpty(artId)) return null;
            if (!Loaded.TryGetValue(artId, out FigurePictures found))
            {
                found = new FigurePictures(artId);
                Loaded[artId] = found;
            }
            return found._poses[(int)FigurePose.Idle] != null ? found : null;
        }

        public bool Has(FigurePose pose) => _poses[(int)pose] != null;

        private string NameOf(FigurePose pose) => _poses[(int)pose] ?? _poses[(int)FigurePose.Idle];

        public Sprite Of(FigurePose pose) => _byName[NameOf(pose)];

        /// <summary>The pose's white silhouette, or null when it was not exported.</summary>
        public Sprite SilhouetteOf(FigurePose pose) =>
            _byName.TryGetValue(NameOf(pose) + CharacterArt.SilhouetteSuffix, out Sprite s) ? s : null;

        /// <summary>The width of a picture that stands <paramref name="height"/> px tall.</summary>
        public float WidthAt(float height)
        {
            Rect r = Of(FigurePose.Idle).rect;
            return height * r.width / r.height;
        }
    }

    /// <summary>
    /// One figure's picture on the field: the art, its flash and its stance light, all moved by the same sway. glowAt is the
    /// stance light's strength at a point, from the picture's centre line and its top, in shares of the figure's height.
    /// </summary>
    internal sealed class FigurePicture
    {
        private const float MaxStepMs = 100f;

        private readonly FigurePictures _pictures;
        private readonly PictureGraphic _art, _flash, _glow;
        private readonly float _height;
        private readonly SwayGrid _grid;
        private readonly float[] _moved;
        private float _seconds;
        private FigurePose _pose;
        private bool _swaying;

        public FigurePicture(FigurePictures pictures, float height, int unit, RectTransform art, RectTransform flash, RectTransform glow,
            Rgba glowColor, Func<float, float, float> glowAt)
        {
            _pictures = pictures;
            _height = height;
            float width = pictures.WidthAt(height);
            _art = PictureGraphic.Make(art, width, height, "picture");
            _flash = PictureGraphic.Make(flash, width, height, "picture-flash");
            _glow = PictureGraphic.Make(glow, width, height, "picture-glow");
            _glow.ScreenBlend = true;
            _glow.Tint = glowColor;
            _glow.Light = (x, y) => glowAt((x - _glow.rectTransform.rect.width / 2f) / height, y / height);
            if (pictures.Sway != null)
            {
                _grid = FigureSway.GridOf(pictures.Sway);
                _moved = new float[2 * _grid.PointCount];
                _seconds = Math.Max(0, unit) * FigureSway.UnitOffsetSeconds;
            }
            Wear(FigurePose.Idle);
        }

        public Rgba FlashColor { set => _flash.Tint = value; }

        /// <summary>Shows the picture of <paramref name="pose"/>. Only the standing picture sways.</summary>
        public void SetPose(FigurePose pose)
        {
            if (pose != _pose) Wear(pose);
        }

        private void Wear(FigurePose pose)
        {
            _pose = pose;
            Sprite sil = _pictures.SilhouetteOf(pose);
            Dress(_art, _pictures.Of(pose));
            Dress(_flash, sil ? sil : _pictures.Of(pose));
            // Without a silhouette the picture itself is screened over the art: it lights up in the flash's colour.
            _flash.ScreenBlend = !sil;
            Dress(_glow, sil ? sil : _pictures.Of(pose));

            _swaying = _grid != null && (pose == FigurePose.Idle || !_pictures.Has(pose));
            if (_swaying) _grid.At(_seconds, Strength, _moved);
            foreach (PictureGraphic g in new[] { _art, _flash, _glow })
            {
                if (_grid != null) g.SetGrid(_grid.Columns, _grid.Rows, _swaying ? _moved : null);
                else g.SetGrid(1, 24, null);   // rows enough for the stance light's falloff
            }
        }

        // A pose's picture may be wider than the standing one (a lunge with a spear): it keeps its shape, centred on the feet.
        private void Dress(PictureGraphic g, Sprite art)
        {
            g.Art = art;
            float idle = _pictures.WidthAt(_height), width = _height * art.rect.width / art.rect.height;
            Ui.Place(g.rectTransform, (idle - width) / 2f, 0f, width, _height);
        }

        private static float Strength => CssTime.ReducedMotion ? 0f : FigureSway.Strength;

        /// <summary>One frame of the sway, on real time: the battle speed does not hurry a breath.</summary>
        public void Step(float dtRealMs, bool flashShown, bool glowShown)
        {
            if (!_swaying) return;
            _seconds = (_seconds + Math.Min(dtRealMs, MaxStepMs) / 1000f) % FigureSway.LoopSeconds;
            _grid.At(_seconds, Strength, _moved);
            _art.OffsetsChanged();
            if (flashShown) _flash.OffsetsChanged();
            if (glowShown) _glow.OffsetsChanged();
        }
    }
}
