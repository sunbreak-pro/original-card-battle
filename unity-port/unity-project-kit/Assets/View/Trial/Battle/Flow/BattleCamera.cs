// How near a battle is seen (battle-visual-v1 §4.14, 2026-12-30 Koudai-san). The backdrop, the hero, the enemies and the
// floor's cells come nearer and draw back together: layer × fight. A unity addition: the JS draws every battle from one
// distance, on a band x 300〜1620. Only a look: which cells exist and who stands where stays the script's.
using System;
using System.Collections.Generic;
using Depiction;

namespace Trial.Battle
{
    public sealed class BattleCamera
    {
        /// <summary>The hero, head to soles, where the whole backdrop shows (Near 1). Any picture of the hero is laid to this by its ArtMarks.</summary>
        public const float HeroAtWhole = 200f;

        /// <summary>A cell is this share of the hero's height.</summary>
        public const float CellOfHero = 0.85f;

        /// <summary>Against several enemies, who stand on neighbouring cells: room for a beast's head behind the one before it.</summary>
        public const float CellOfHeroInGroup = 1f;

        /// <summary>The line's longest, centred on the screen: 180 px stay free on both sides for a figure wider than its cell.</summary>
        public const float MaxLine = 1560f;

        /// <summary>The height a silhouette's own (226 / 264 px, FigureFrame.HeightFor) was drawn beside.</summary>
        private const float HeroOfSilhouettes = 272f;

        // Deeper layers are seen from further off, so the hero is smaller in them.
        private static readonly float[] LayerNear = { 1.20f, 1.15f, 1.10f, 1.10f, 1.05f, 1f, 1f };

        // By the art id of the enemy; one not listed is seen as its layer is. A parasite has its host's: it rises in the host's
        // fight, and the camera is set as the battle opens.
        private static readonly Dictionary<string, float> FightNear = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            ["shadow_hound"] = 0.90f,
            ["sprout_stag"] = 0.92f,
            ["sprout_stag_bud"] = 0.92f,
            ["mushroom_folk"] = 1.08f,
            ["forest_slime"] = 1.08f,
        };

        /// <summary>The layer whose camera the heights on FigureHeights were chosen under.</summary>
        private const int HeightsLayer = 1;

        /// <summary>The furthest a camera draws back: where the wide art is shown whole.</summary>
        public const float Furthest = 1f / global::Backdrop.BackdropArt.WideReach;

        /// <summary>A cell seen from further off than the whole backdrop is no narrower than this, which the number panels need (8 cells on the old 1320 px band).</summary>
        public const float NarrowestCell = 165f;

        /// <summary>1 shows the whole backdrop; 1.2 shows the part 1/1.2 as wide; under 1 more than it, from the wide art.</summary>
        public float Near { get; }
        public int Cells { get; }
        public float HeroHeight { get; }
        public float CellWidth { get; }
        public float Left { get; }
        public float Right => Left + Cells * CellWidth;

        private readonly bool _boss, _group;

        /// <summary>The nearness the enemies are drawn at: the fight's own, also once At moved the rest.</summary>
        private readonly float _enemiesNear;

        private BattleCamera(float near, float enemiesNear, bool boss, bool group, int cells)
        {
            Near = near;
            Cells = Math.Max(1, cells);
            HeroHeight = HeroAtWhole * near;
            CellWidth = Math.Min(Math.Max(NarrowestCell, (float)Math.Round(HeroHeight * (group ? CellOfHeroInGroup : CellOfHero))), MaxLine / Cells);
            Left = (L.W - Cells * CellWidth) / 2f;
            _enemiesNear = enemiesNear;
            _boss = boss;
            _group = group;
        }

        /// <summary>The camera of a battle on `layer` against the enemies wearing `artIds`: of several, the one that wants most room sets it.</summary>
        public static BattleCamera For(int layer, bool boss, IEnumerable<string> artIds, int cells)
        {
            float fight = float.PositiveInfinity;
            int enemies = 0;
            foreach (string id in artIds ?? Array.Empty<string>())
            {
                fight = Math.Min(fight, FightNearOf(id));
                enemies++;
            }
            if (float.IsPositiveInfinity(fight)) fight = 1f;
            float near = boss ? 1f : NearOf(layer, fight);
            return new BattleCamera(near, near, boss, enemies > 1, cells);
        }

        private static float FightNearOf(string artId) => FightNear.TryGetValue(artId ?? "", out float n) ? n : 1f;

        /// <summary>
        /// This camera drawn back to `near`, or brought to it, its enemies as tall on the screen as before: only the hero and the
        /// backdrop change size beside them.
        /// </summary>
        public BattleCamera At(float near)
        {
            near = Math.Max(Furthest, near);
            return new BattleCamera(near, _enemiesNear, _boss, _group, Cells);
        }

        // Under 1 the layer's own art would not reach the screen's edges; a fight that wants it goes through At.
        private static float NearOf(int layer, float fight) =>
            Math.Max(1f, LayerNear[Math.Max(1, Math.Min(LayerNear.Length, layer)) - 1] * fight);

        /// <summary>An enemy's height: its picture's on FigureHeights, or its silhouette's (`pictured` false), as this camera sees it.</summary>
        public float EnemyHeight(string artId, int size, bool pictured)
        {
            float own = pictured ? FigureHeights.Of(artId) : 0f;
            // Its height was chosen beside the hero of its own fight, so beside others it keeps that proportion to the hero.
            return own > 0f ? own * (_boss ? 1f : _enemiesNear / NearOf(HeightsLayer, FightNearOf(artId))) : FigureFrame.HeightFor(size) * HeroHeight / HeroOfSilhouettes;
        }

        /// <summary>A figure stands in the middle of the cells it takes.</summary>
        public float FeetX(int cell, int size) => Left + (cell - 1 + Math.Max(1, size) * 0.5f) * CellWidth;

        public float TileLeft(int cell) => Left + (cell - 1) * CellWidth + FloorSpec.Inset;

        public float TileWidth => CellWidth - FloorSpec.Inset * 2f;

        public bool Same(BattleCamera o) => o != null && Near == o.Near && Cells == o.Cells;
    }
}
