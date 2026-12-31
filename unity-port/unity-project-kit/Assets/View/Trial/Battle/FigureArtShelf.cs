// The standing pictures the trial battle can put on its figures (#772).
//
// The pictures stay where asset-intake.md §4 puts them (Assets/Art/Characters/<id>/), outside Resources, so the trial
// cannot load them by path. This shelf, kept under Resources, refers to them instead; the Editor rebuilds it from the
// folders whenever a picture there is imported, moved or deleted (Trial/Editor/FigureArtShelfBuilder.cs). A missing
// shelf or a missing entry leaves the figure in its silhouette.
using System;
using Depiction;
using UnityEngine;

namespace Trial.Battle
{
    public sealed class FigureArtShelf : ScriptableObject
    {
        /// <summary>Resources/Trial/FigureArtShelf.asset (under Assets/View/Resources).</summary>
        public const string ResourcePath = "Trial/FigureArtShelf";

        [Serializable]
        public sealed class Entry
        {
            [Tooltip("The art id the script names, as the folder under Assets/Art/Characters is named.")]
            public string id = "";
            public Sprite idle;
            public Sprite act;
            public Sprite hit;
            public Sprite down;
            [Tooltip("The standing picture cut into parts (Depiction.FigureRig's, or FoeActs.PartNames), in their order; empty for a figure that is not cut.")]
            public Sprite[] parts = Array.Empty<Sprite>();
            [Tooltip("The leaves that circle it, side by side (Depiction.FoeActs.LeavesPart); empty for a figure without them.")]
            public Sprite leaves;
        }

        public Entry[] entries = Array.Empty<Entry>();

        private static FigureArtShelf _loaded;
        private static bool _looked;

        // Domain reload may be off: a shelf built between runs is looked up again on the next play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = null;
            _looked = false;
        }

        /// <summary>The shelf under Resources, loaded once per play; null when there is none.</summary>
        public static FigureArtShelf Loaded
        {
            get
            {
                if (!_looked)
                {
                    _looked = true;
                    _loaded = Resources.Load<FigureArtShelf>(ResourcePath);
                }
                return _loaded ? _loaded : null;
            }
        }

        /// <summary>The idle picture of `id` on the loaded shelf; null when there is no shelf, no entry or no picture.</summary>
        public static Sprite IdleOf(string id)
        {
            FigureArtShelf shelf = Loaded;
            return shelf ? shelf.Idle(id) : null;
        }

        /// <summary>The pose whose picture `id` wears for `pose`: its own when there is one, else the standing one.</summary>
        public static FigurePose Worn(string id, FigurePose pose)
        {
            FigureArtShelf shelf = Loaded;
            Entry e = shelf ? shelf.Find(id) : null;
            return e == null ? FigurePose.Idle : CharacterArt.Worn(pose, e.act, e.hit, e.down);
        }

        /// <summary>The picture of `id` for exactly `pose`; null when it has none.</summary>
        public static Sprite Of(string id, FigurePose pose)
        {
            FigureArtShelf shelf = Loaded;
            Entry e = shelf ? shelf.Find(id) : null;
            if (e == null) return null;
            Sprite s = pose == FigurePose.Act ? e.act : pose == FigurePose.Hit ? e.hit : pose == FigurePose.Down ? e.down : e.idle;
            return s ? s : null;
        }

        /// <summary>The leaves that circle `id`; null when there is no picture of them.</summary>
        public static Sprite LeavesOf(string id)
        {
            FigureArtShelf shelf = Loaded;
            Sprite s = shelf ? shelf.Find(id)?.leaves : null;
            return s ? s : null;
        }

        /// <summary>The `count` parts of `id`'s standing picture in their order; null unless every one is there.</summary>
        public static Sprite[] PartsOf(string id, int count)
        {
            FigureArtShelf shelf = Loaded;
            Sprite[] parts = shelf ? shelf.Find(id)?.parts : null;
            if (parts == null || parts.Length != count) return null;
            foreach (Sprite s in parts)
                if (!s) return null;
            return parts;
        }

        public Sprite Idle(string id)
        {
            Entry e = Find(id);
            return e != null && e.idle ? e.idle : null;
        }

        private Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id) || entries == null) return null;
            foreach (Entry e in entries)
                if (e != null && e.id == id) return e;
            return null;
        }
    }
}
