using System;
using System.Collections.Generic;
using System.Linq;

namespace CommandCore
{
    /// <summary>command_battle_v1 §2 and §6: every technique, and the ones learned from chains. The numbers are the prototype's.</summary>
    public static class CommandCatalog
    {
        private static CommandDef Attack(string id, string name, int power, int min, int max) =>
            new CommandDef(id, name, CommandKind.Attack) { Power = power, ReachMin = min, ReachMax = max };

        private static CommandDef Guard(string id, string name, int guard) =>
            new CommandDef(id, name, CommandKind.Guard) { Guard = guard };

        private static CommandDef Skill(string id, string name) => new CommandDef(id, name, CommandKind.Skill);

        public static readonly IReadOnlyList<CommandDef> Basic = new[]
        {
            Attack("kesa", "袈裟斬り", 8, 0, 2) with { Dash = 1, LitWhen = LitWhen.JustMoved, Lit = new LitBonus(Power: 4) },
            Attack("over", "大上段", 4, 0, 1) with { Hits = 2, LitWhen = LitWhen.FoeNotAttacking, Lit = new LitBonus(Power: 3) },
            Attack("rise", "斬上げ", 9, 0, 2) with { Move = -1, LitWhen = LitWhen.GapIs, LitThreshold = 0, Lit = new LitBonus(Power: 3) },
            Attack("sweep", "横薙ぎ", 4, 0, 2) with { Hits = 3, HitsAll = true, LitWhen = LitWhen.FoesInReach, LitThreshold = 2, Lit = new LitBonus(Power: 1) },
            Attack("thrust", "突き", 6, 1, 2) with { LitWhen = LitWhen.GapIs, LitThreshold = 2, Lit = new LitBonus(Power: 5) },
            Attack("pommel", "柄当て", 11, 0, 0) with
            {
                Blow = new BlowEffects(Push: 1), LitWhen = LitWhen.GuardAtLeast, LitThreshold = 6, Lit = new LitBonus(Power: 5),
            },
            Attack("throw", "投げ刃", 2, 1, 6) with { Hits = 3, LitWhen = LitWhen.GapAtLeast, LitThreshold = 3, Lit = new LitBonus(Power: 1) },
            Attack("trip", "足払い", 2, 0, 1) with
            {
                Hits = 2,
                Blow = new BlowEffects(Slows: true, Cracks: 1), LitWhen = LitWhen.FoeMoving, Lit = new LitBonus(Power: 2),
            },

            Guard("iron", "鉄の受け", 8) with { LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 3) },
            Guard("parry", "見切り", 4) with { Riposte = 7, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Riposte: 4) },
            Guard("deflect", "弾き", 5) with { Dulls = 3, LitWhen = LitWhen.GapIs, LitThreshold = 0, Lit = new LitBonus(Guard: 3) },
            Guard("walk", "受け歩き", 5) with { Move = 1, LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Guard: 3) },
            Guard("yield", "退き受け", 5) with { Move = -1, LitWhen = LitWhen.GapAtMost, LitThreshold = 1, Lit = new LitBonus(Guard: 3) },
            Guard("knot", "結び受け", 3) with { GuardPerUsed = 3, LitWhen = LitWhen.UsedBefore, LitThreshold = 3 },

            Skill("focus", "集中") with { Focus = 5 },
            Skill("shadow", "影踏み") with { Move = 3, LitWhen = LitWhen.FoeAttacking, Lit = new LitBonus(Focus: 5) },
            Skill("leap", "後ろ跳び") with { Move = -3, Guard = 2, LitWhen = LitWhen.GapIs, LitThreshold = 0, Lit = new LitBonus(Guard: 4) },
            Skill("breath", "息継ぎ") with { NextRecovery = 1, Guard = 0, LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Guard: 4) },

            Skill("remain", "残り身") with { Move = -1, Focus = 3, Guard = 2, LitWhen = LitWhen.GapAtMost, LitThreshold = 1, Lit = new LitBonus(Guard: 5) },
            Skill("sew", "影縫い") with { Guard = 5, Sews = true, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 5) },
            Guard("veil", "影の受け", 4) with { LitWhen = LitWhen.JustMoved, Lit = new LitBonus(Guard: 6) },
            Guard("duck", "くぐり受け", 3) with { Move = 2, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 5) },

            Attack("brush", "打ち払い", 9, 0, 1) with { Guard = 4, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 3) },
            Skill("brace", "踏ん張り") with { Guard = 4, Focus = 3, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 3) },
            Skill("draw", "引き寄せ") with { Guard = 3, Pull = 3, LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Guard: 3) },
            Skill("root", "据え腰") with { Heft = 12, LitWhen = LitWhen.GuardAtLeast, LitThreshold = 12 },

            Attack("skip", "水切り", 1, 2, 8) with { Hits = 4, HitsAll = true, LitWhen = LitWhen.GapAtLeast, LitThreshold = 3, Lit = new LitBonus(Power: 1) },
            Skill("ford", "流れ足") with { Guard = 3, SeekGap = 4, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 3) },
            Skill("still", "澄まし") with { Guard = 4, Tide = 1, LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Guard: 3) },
            Guard("divert", "押し流し", 5) with
            {
                Blow = new BlowEffects(Push: 2), Yields = true, LitWhen = LitWhen.GapIs, LitThreshold = 0, Lit = new LitBonus(Guard: 3),
            },
            Attack("surge", "返し波", 7, 0, 2) with
            {
                Blow = new BlowEffects(Push: 2), Yields = true, LitWhen = LitWhen.GapIs, LitThreshold = 0, Lit = new LitBonus(Power: 4),
            },
            Guard("calm", "凪の受け", 7) with { LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Guard: 4) },

            Skill("step", "大踏み") with { Move = 1, Focus = 3, LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Focus: 3) },
            Skill("kindle", "焚きつけ") with { Focus = 10, HpCost = 1, LitWhen = LitWhen.FoeCracked },
            Guard("close", "詰め受け", 5) with
            {
                Move = 1, Blow = new BlowEffects(Cracks: 1), LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Guard: 3),
            },
            Guard("press", "押さえ受け", 7) with { LitWhen = LitWhen.FoeCracked, Lit = new LitBonus(Guard: 5) },

            // Found on the road only; no derived technique is built on these.
            Attack("flurry", "散らし斬り", 4, 0, 2) with { Hits = 3, LitWhen = LitWhen.EchoHeld, Lit = new LitBonus(Power: 1) },
            Attack("fang", "影牙", 5, 1, 3) with { Hits = 2, Dash = 2, LitWhen = LitWhen.GapAtLeast, LitThreshold = 3, Lit = new LitBonus(Power: 4) },
            Guard("haze", "霞退き", 4) with { Move = -2, Echo = 1, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 4) },
            Attack("drop", "打ち下ろし", 13, 0, 1) with { LitWhen = LitWhen.BankAtLeast, LitThreshold = 10, Lit = new LitBonus(Power: 5) },
            Attack("rain", "雨垂れ", 1, 3, 7) with { Hits = 6, LitWhen = LitWhen.DropsAtLeast, LitThreshold = 4, Lit = new LitBonus(Power: 1) },
            Skill("float", "浮き身") with { Move = -1, Guard = 2, Tide = 1, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 3) },
            Skill("wade", "瀬渡り") with { Move = 2, Guard = 3, LitWhen = LitWhen.GapAtLeast, LitThreshold = 4, Lit = new LitBonus(Guard: 3) },
            Guard("eddy", "淀み受け", 5) with
            {
                Blow = new BlowEffects(Slows: true), LitWhen = LitWhen.GapAtLeast, LitThreshold = 2, Lit = new LitBonus(Guard: 3),
            },
            Attack("spark", "火花斬り", 2, 0, 1) with { Hits = 3, LitWhen = LitWhen.FocusAtLeast, LitThreshold = 10, Lit = new LitBonus(Power: 1) },
            Skill("scorch", "焦がし") with
            {
                Guard = 2, Blow = new BlowEffects(Cracks: 2), LitWhen = LitWhen.GapIs, LitThreshold = 0, Lit = new LitBonus(Guard: 4),
            },
            Guard("ember", "火の粉払い", 5) with { Focus = 3, LitWhen = LitWhen.UnderAttack, Lit = new LitBonus(Guard: 3) },
        };

        /// <summary>command_battle_v1 §6: a chain of §4.1 learned as a technique. It shares the chain's id, so it sets off what the chain would.</summary>
        public static readonly IReadOnlyList<CommandDef> Learned = new[]
        {
            Learn("c_shadow", 0, 2) with { Dash = 1 },
            Learn("c_swallow", 0, 1) with { Move = -1 },
            Learn("c_split", 0, 1),
            Learn("c_crush", 0, 1),
            Learn("c_flash", 1, 3) with { Power = 3 },
            Learn("c_after", 0, 1),
            Learn("c_hilt", 0, 0),
            Learn("c_retreat", 1, 6),
            Learn("c_whirl", 0, 1),
            Learn("c_three", 0, 1) with { Power = 10, Blow = BlowEffects.None },
            Learn("c_arc", 0, 1) with { LitWhen = LitWhen.FoeGuarded, Lit = new LitBonus(Power: 3) },
            Learn("c_toss", 0, 1) with { Move = -1 },
            Learn("c_pierce", 1, 3),
            Learn("c_oni", 0, 1),
        };

        private static CommandDef Learn(string chainId, int min, int max)
        {
            var chain = ChainCatalog.Get(chainId);
            return Attack(chain.Id, chain.Name, chain.Power, min, max) with
            {
                HitsAll = chain.HitsAll,
                Hits = chain.Hits,
                Blow = chain.Blow,
                Guard = chain.Guard > 0 ? chain.Guard : (int?)null,
                ChainId = chain.Id,
            };
        }

        private static readonly IReadOnlyDictionary<string, CommandDef> ById =
            Basic.Concat(Learned).ToDictionary(c => c.Id, StringComparer.Ordinal);

        public static CommandDef Get(string id) =>
            ById.TryGetValue(id, out var def) ? def : throw new ArgumentException($"No technique \"{id}\".", nameof(id));
    }

    /// <summary>command_battle_v1 §4: the 派生技, and the ones set off by 派生技.</summary>
    public static class ChainCatalog
    {
        private static ChainDef Chain(string id, string name, int power, int far, params string[] parts) =>
            new ChainDef(id, name, parts, power, far);

        /// <summary>In the order they are looked up: where two answer to the same techniques, the first one wins.</summary>
        public static readonly IReadOnlyList<ChainDef> All = new[]
        {
            Chain("c_shadow", "影斬り", 5, 2, "shadow", "kesa") with { Hits = 2, Blow = new BlowEffects(Pierces: true) },
            Chain("c_swallow", "燕返し", 5, 3, "kesa", "rise") with { Hits = 2 },
            Chain("c_split", "兜割り", 11, 2, "focus", "over") with { Blow = new BlowEffects(CracksGuard: true, Cracks: 1) },
            Chain("c_crush", "崩し袈裟", 11, 2, "trip", "kesa") with { Blow = new BlowEffects(Cracks: 2) },
            Chain("c_flash", "一閃", 4, 3, "still", "thrust") with { Hits = 4 },
            Chain("c_after", "後の先", 14, 2, "parry", "kesa") with { Guard = 3 },
            Chain("c_hilt", "返し柄", 15, 2, "iron", "pommel") with { Blow = new BlowEffects(Push: 2, Dulls: 5) },
            Chain("c_retreat", "退き刃", 2, 9, "leap", "throw") with { Hits = 5, Blow = new BlowEffects(Slows: true) },
            Chain("c_whirl", "旋風", 3, 2, "shadow", "sweep") with { Hits = 2, HitsAll = true, Blow = new BlowEffects(Push: 1) },
            Chain("c_three", "三段崩し", 18, 3, "trip", "kindle", "over") with { Blow = new BlowEffects(Stalls: true) },
            Chain("c_arc", "弧月", 3, 3, "sweep", "rise") with { Hits = 2, Stays = true, GuardedBonus = 3 },
            Chain("c_moon", "月落とし", 11, 3, "c_arc", "kesa") with { Blow = new BlowEffects(Pierces: true) },
            Chain("c_toss", "跳ね上げ", 14, 3, "deflect", "brush") with { Blow = new BlowEffects(Slows: true, Dulls: 4) },
            Chain("c_pierce", "貫き", 13, 3, "walk", "thrust") with { Blow = new BlowEffects(Pierces: true) },
            Chain("c_oni", "鬼断ち", 13, 2, "step", "over"),

            Chain("g_eclipse", "月蝕", 5, 3, "c_shadow", "c_moon") with { Hits = 2, Blow = new BlowEffects(Pierces: true) },
            Chain("g_hien", "飛燕", 2, 7, "c_flash", "c_retreat") with { Hits = 7, Blow = new BlowEffects(Slows: true) },
            Chain("g_fall", "燕落とし", 5, 3, "c_swallow", "c_split") with { Hits = 3, Blow = new BlowEffects(Dulls: 6) },
            Chain("g_storm", "黒嵐", 3, 2, "c_whirl", "c_shadow") with { Hits = 4, HitsAll = true },
            Chain("g_heaven", "天地断ち", 16, 3, "c_split", "c_oni"),
            Chain("g_sakuya", "朔夜", 4, 9, "g_eclipse", "shadow", "breath") with { Hits = 5, HitsAll = true, Blow = new BlowEffects(Pierces: true) },
            Chain("g_ebb", "引き潮", 2, 9, "g_hien", "still") with { Hits = 6, Guard = 6 },
            Chain("g_mirror", "明鏡", 2, 9, "g_ebb", "breath", "throw") with { Hits = 10, Blow = new BlowEffects(Stalls: true) },
            Chain("g_crag", "山崩し", 16, 3, "c_after", "c_toss") with { Blow = new BlowEffects(Dulls: 5) },
            Chain("g_fudo", "不動", 14, 4, "g_crag", "iron") with { Guard = 12 },
            Chain("g_kongo", "金剛", 40, 4, "g_fudo", "walk", "kesa") with { Guard = 12, Blow = new BlowEffects(Pierces: true) },
            Chain("g_blaze", "火走り", 10, 4, "g_heaven", "trip") with { HitsAll = true, Blow = new BlowEffects(Cracks: 2) },
            Chain("g_sun", "日輪", 7, 5, "g_blaze", "focus", "kesa") with { Hits = 3 },
        };

        private static readonly IReadOnlyDictionary<string, ChainDef> ById = All.ToDictionary(c => c.Id, StringComparer.Ordinal);

        public static bool IsChain(string id) => ById.ContainsKey(id);

        public static ChainDef Get(string id) =>
            ById.TryGetValue(id, out var def) ? def : throw new ArgumentException($"No chain \"{id}\".", nameof(id));

        /// <summary>The chains made of techniques alone.</summary>
        public static readonly IReadOnlyList<ChainDef> OfCommands = All.Where(c => !c.Parts.Any(IsChain)).ToList();

        /// <summary>The chains whose first part is a chain.</summary>
        public static readonly IReadOnlyList<ChainDef> OfChains = All.Where(c => IsChain(c.Parts[0])).ToList();

        /// <summary>1 for a chain of techniques alone, and one more than the highest chain among its parts for the others.</summary>
        public static int TierOf(ChainDef chain) => 1 + chain.Parts.Where(IsChain).Select(p => TierOf(Get(p))).DefaultIfEmpty(0).Max();

        /// <summary>The techniques a chain takes in all, in order.</summary>
        public static IReadOnlyList<string> Flatten(ChainDef chain)
        {
            if (chain == null) throw new ArgumentNullException(nameof(chain));
            return chain.Parts.SelectMany(p => IsChain(p) ? Flatten(Get(p)) : new[] { p }).ToList();
        }
    }

    /// <summary>command_battle_v1 §7: the four 流派 and the techniques any of them may use.</summary>
    public static class LineageCatalog
    {
        public static readonly IReadOnlyList<LineageDef> All = new[]
        {
            new LineageDef(
                "shadow", "月影流", CommandStance.Shifting,
                new[] { "c_shadow", "c_swallow", "c_whirl", "c_arc", "c_moon", "g_storm", "g_eclipse", "g_sakuya", "g_fall" },
                new[] { "rise", "shadow", "remain", "sew", "veil", "duck", "flurry", "fang", "haze" },
                new[] { "rise", "flurry", "shadow", "remain", "veil", "duck" },
                new[] { "rise", "kesa", "shadow", "remain", "veil", "duck" }),
            new LineageDef(
                "iron", "鋼鉄流", CommandStance.IronWall,
                new[] { "c_after", "c_hilt", "c_toss", "c_pierce", "g_crag", "g_fudo", "g_kongo" },
                new[] { "pommel", "brush", "brace", "draw", "root", "iron", "parry", "deflect", "walk", "drop" },
                new[] { "pommel", "brush", "brace", "iron", "parry", "deflect", "walk" },
                new[] { "kesa", "pommel", "brace", "focus", "iron", "parry" }),
            new LineageDef(
                "water", "明水流", CommandStance.Water,
                new[] { "c_flash", "c_retreat", "g_hien", "g_ebb", "g_mirror" },
                new[] { "throw", "skip", "surge", "leap", "still", "ford", "wade", "divert", "calm", "rain", "float", "eddy" },
                new[] { "throw", "skip", "surge", "leap", "still", "divert", "calm" },
                new[] { "throw", "skip", "leap", "still", "divert", "calm" }),
            new LineageDef(
                "moon", "烈火流", CommandStance.Moon,
                new[] { "c_split", "c_crush", "c_three", "c_oni", "g_fall", "g_heaven", "g_blaze", "g_sun" },
                new[] { "over", "trip", "step", "kindle", "close", "press", "spark", "scorch", "ember" },
                new[] { "over", "trip", "spark", "step", "kindle", "close", "press" },
                new[] { "over", "trip", "step", "kindle", "close", "press" }),
        };

        public static readonly IReadOnlyList<string> Common = new[] { "sweep", "kesa", "thrust", "focus", "breath", "yield", "knot" };

        /// <summary>command_battle_v1 §7.3: the common ones every life begins with, next to <see cref="LineageDef.First"/>. No fall takes them away.</summary>
        public static readonly IReadOnlyList<string> Start = new[] { "sweep", "kesa", "focus", "yield" };

        /// <summary>The chains that join two 流派: both hold them, and they come only in a fight with both.</summary>
        public static readonly IReadOnlyList<string> Joint = new[] { "g_fall" };

        public static LineageDef Get(string id) =>
            All.FirstOrDefault(l => l.Id == id) ?? throw new ArgumentException($"No lineage \"{id}\".", nameof(id));

        public static bool MaySetOff(IReadOnlyList<string> lineages, string chainId)
        {
            var holders = All.Where(l => l.Chains.Contains(chainId)).Select(l => lineages.Contains(l.Id));
            return Joint.Contains(chainId) ? holders.All(h => h) : holders.Any(h => h);
        }

        /// <summary>A technique learned from a chain goes with the chain.</summary>
        public static bool MayTake(IReadOnlyList<string> lineages, string commandId)
        {
            string? chain = CommandCatalog.Get(commandId).ChainId;
            return chain != null ? MaySetOff(lineages, chain) : Common.Contains(commandId) || lineages.Any(l => Get(l).Commands.Contains(commandId));
        }

        /// <summary>command_battle_v1 §7.3: whether a basic technique is in hand: one a life with these 流派 begins with, or one found on the road.</summary>
        public static bool IsHeld(IReadOnlyList<string> lineages, string commandId, IReadOnlyCollection<string> found) =>
            MayTake(lineages, commandId) && (found.Contains(commandId) || Start.Contains(commandId) || lineages.Any(l => Get(l).First.Contains(commandId)));

        /// <summary>The basic techniques these 流派 may use and do not hold yet: what an event may give.</summary>
        public static IReadOnlyList<string> Lacking(IReadOnlyList<string> lineages, IReadOnlyCollection<string> found) =>
            Common.Concat(lineages.SelectMany(l => Get(l).Commands)).Where(id => !IsHeld(lineages, id, found)).ToList();

        /// <summary>
        /// What a 流派 takes along by itself: the ones it starts with, the rest of its own, then the common ones, until each kind is
        /// full. <paramref name="found"/> limits it to what is in hand; null for all. With fewer places than twelve, its six come first.
        /// </summary>
        public static IReadOnlyList<string> DeckOf(LineageDef lineage, IReadOnlyCollection<string>? found = null, int slots = CommandRules.AllSlots)
        {
            var full = lineage.First.Concat(lineage.Commands).Concat(Common).Distinct().Where(id => found == null || IsHeld(new[] { lineage.Id }, id, found))
                .GroupBy(id => CommandCatalog.Get(id).Kind).SelectMany(g => g.Take(CommandRules.SlotsPerKind)).ToList();
            if (slots >= CommandRules.AllSlots) return full;
            var deck = new List<string>();
            foreach (string id in lineage.Six.Concat(full))
                if (!deck.Contains(id) && CommandRules.Fits(deck.Append(id), slots)) deck.Add(id);
            return deck;
        }

        /// <summary>What the stance adds to the chain's blow, set off or used as a learned technique.</summary>
        public static int PowerFor(CommandStance stance, string chainId) =>
            All.Any(l => l.Stance == stance && l.Chains.Contains(chainId)) ? CommandRules.LineagePower : 0;
    }
}
