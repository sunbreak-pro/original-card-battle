using System;
using System.Collections.Generic;
using System.Linq;

namespace CommandCore
{
    /// <summary>
    /// command_battle_v1 §6.1: a 伝書 is the written order of a chain. Whole, it names every part; incomplete, all but the
    /// last. A chain goes off only with one of the two at hand, and going off makes it whole.
    /// </summary>
    public static class Scrolls
    {
        /// <summary>How often the chain a higher one begins with has to come out before the incomplete 伝書 of the higher one is there by itself.</summary>
        public const int HintAt = 5;

        /// <summary>The parts of a 伝書 an explorer with nothing of it has to find. A 派生技's incomplete one is there from the start.</summary>
        public static int PartsOf(ChainDef chain) => ChainCatalog.TierOf(chain) == 1 ? 1 : 2;

        /// <param name="uses">How often each chain came out.</param>
        /// <param name="hints">The chains whose incomplete 伝書 was found.</param>
        public static bool IsHinted(ChainDef chain, Func<string, int> uses, IReadOnlyCollection<string> hints) =>
            ChainCatalog.TierOf(chain) == 1 || hints.Contains(chain.Id) || uses(chain.Parts[0]) >= HintAt;

        /// <summary>The chains that go off in a fight.</summary>
        /// <param name="whole">The chains whose 伝書 is whole.</param>
        public static IReadOnlyList<string> AtHand(IReadOnlyCollection<string> whole, Func<string, int> uses, IReadOnlyCollection<string> hints) =>
            ChainCatalog.All.Where(c => whole.Contains(c.Id) || IsHinted(c, uses, hints)).Select(c => c.Id).ToList();

        /// <summary>
        /// What may be found by a life with these 流派: the 派生技 that are not whole, and the higher ones whose chains all are.
        /// </summary>
        public static IReadOnlyList<ChainDef> Lacking(IReadOnlyList<string> lineages, IReadOnlyCollection<string> whole) =>
            ChainCatalog.All.Where(c => !whole.Contains(c.Id) && LineageCatalog.MaySetOff(lineages, c.Id) && c.Parts.Where(ChainCatalog.IsChain).All(whole.Contains)).ToList();
    }
}
