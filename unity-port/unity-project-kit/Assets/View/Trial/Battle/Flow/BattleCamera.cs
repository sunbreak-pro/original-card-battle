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
        public const float CellOfHero = 0.75f;

        /// <summary>The narrowest cell the number panels were laid out for: 8 cells on the old 1320 px band.</summary>
        public const float MinCell = 165f;

        /// <summary>The cells of an enemy on several are together as wide as it stands (ArtBody.Span) and this. The body of one on a single cell may reach over its neighbours' (2026-12-31 Koudai-san).</summary>
        public const float SpanRoom = 16f;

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

        // A boss too large to show beside a hero of the usual size: the hero stands this much smaller, before a backdrop painted from
        // as far off (2027-01-01 Koudai-san, of 大黒蛇: more of the place, and more of its length). By the art id.
        private static readonly Dictionary<string, float> HeroBeside = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            ["miasma_priest"] = 0.83f,
        };

        /// <summary>The layer whose camera the heights on FigureHeights were chosen under.</summary>
        private const int HeightsLayer = 1;

        /// <summary>1 shows the whole backdrop; 1.2 shows the part 1/1.2 as wide.</summary>
        public float Near { get; }
        public int Cells { get; }
        public float HeroHeight { get; }
        public float CellWidth { get; }
        public float Left { get; }
        public float Right => Left + Cells * CellWidth;

        private readonly bool _boss;

        private BattleCamera(float near, bool boss, float hero, float bodyCell, int cells)
        {
            Near = near;
            Cells = Math.Max(1, cells);
            HeroHeight = HeroAtWhole * near * hero;
            float cell = Math.Max(MinCell, Math.Max(HeroHeight * CellOfHero, bodyCell));
            CellWidth = Math.Min((float)Math.Round(cell), MaxLine / Cells);
            Left = (L.W - Cells * CellWidth) / 2f;
            _boss = boss;
        }

        /// <summary>
        /// The camera of a battle on `layer` against `enemies` (Size: the cells each takes): of several, the one that wants most
        /// room sets it. Every cell of a line is as wide, so that a step is as long anywhere.
        /// </summary>
        public static BattleCamera For(int layer, bool boss, IEnumerable<(string ArtId, int Size)> enemies, int cells)
        {
            var list = new List<(string ArtId, int Size)>(enemies ?? Array.Empty<(string, int)>());
            float fight = float.PositiveInfinity;
            foreach ((string id, int _) in list) fight = Math.Min(fight, FightNearOf(id));
            // A long line (the command battle's ten cells) is seen from as far off as its cells keep their share of the hero.
            float near = boss ? 1f : Math.Max(1f, Math.Min(NearOf(layer, float.IsPositiveInfinity(fight) ? 1f : fight), MaxLine / Math.Max(1, cells) / (HeroAtWhole * CellOfHero)));
            float bodyCell = 0f, hero = 1f;
            if (boss)
                foreach ((string id, int _) in list)
                    if (HeroBeside.TryGetValue(id ?? "", out float small)) hero = Math.Min(hero, small);
            foreach ((string id, int size) in list)
                if (size > 1) bodyCell = Math.Max(bodyCell, (SpanAt(id, near, boss) + SpanRoom) / size);
            return new BattleCamera(near, boss, hero, bodyCell, cells);
        }

        private static float SpanAt(string artId, float near, bool boss) =>
            (ArtStand.BodyOf(artId)?.Span ?? 0f) * ArtStand.ScaleOf(artId, FigureHeights.Of(artId)) * near / FiledNear(artId, boss);

        /// <summary>The near `artId`'s height on FigureHeights was chosen under.</summary>
        private static float FiledNear(string artId, bool boss) => boss ? 1f : NearOf(HeightsLayer, FightNearOf(artId));

        private static float FightNearOf(string artId) => FightNear.TryGetValue(artId ?? "", out float n) ? n : 1f;

        // Under 1 the backdrop would not reach the screen's edges.
        private static float NearOf(int layer, float fight) =>
            Math.Max(1f, LayerNear[Math.Max(1, Math.Min(LayerNear.Length, layer)) - 1] * fight);

        /// <summary>An enemy's height: its picture's on FigureHeights, or its silhouette's (`pictured` false), as this camera sees it.</summary>
        public float EnemyHeight(string artId, int size, bool pictured)
        {
            float own = pictured ? FigureHeights.Of(artId) : 0f;
            // Its height was chosen beside the hero of its own fight, so beside others it keeps that proportion to the hero.
            return own > 0f ? own * Near / FiledNear(artId, _boss) : FigureFrame.HeightFor(size) * HeroHeight / HeroOfSilhouettes;
        }

        /// <summary>A figure stands in the middle of the cells it takes.</summary>
        public float FeetX(int cell, int size) => Left + (cell - 1 + Math.Max(1, size) * 0.5f) * CellWidth;

        public float TileLeft(int cell) => Left + (cell - 1) * CellWidth + FloorSpec.Inset;

        public float TileWidth => CellWidth - FloorSpec.Inset * 2f;

        public bool Same(BattleCamera o) => o != null && Near == o.Near && Cells == o.Cells && CellWidth == o.CellWidth;
    }
}
