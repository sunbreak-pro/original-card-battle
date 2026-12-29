// When the journal's 「戦い方」 page opens by itself (#1105, Koudai-san 2026-11-29): once, at the start of the first fight the
// save has not shown it in, and the fight waits until it is closed. The router (Trial.Boot.Main) asks here and only holds
// the battle scene and mounts the drawer; the verdict and the hold are pure C# so dotnet test can walk them.
//
// - A fight the router resumes from a reload is under way, not starting: it never opens there (a save from before #1105
//   sees the page at its next fresh fight instead).
// - The mark goes into the save as the page opens, not as it closes: the router writes the save at once, so a reload
//   while the page is open, the second fight of a chain, and the next descent find it read.
// - Only the router's battles ask: the dev boots (BattleDevBoot, MetaDevBoot) and ?autobattle mount no router fight, so
//   the page never opens there and nothing is marked.
// Engine-free (no UnityEngine).
namespace Trial.Bridge
{
    public sealed class PlayGuideGate
    {
        /// <summary>The page is open over a fight that has not started yet.</summary>
        public bool Holding { get; private set; }

        /// <summary>Whether the fight on screen may run: false while the page holds it.</summary>
        public bool FightMayStart => !Holding;

        /// <summary>Whether the page opens over a fight with this save, before it is marked (no state changes).</summary>
        public static bool OpensAt(TrialSave save, bool fightStart) => fightStart && save != null && !save.GuideRead;

        /// <summary>
        /// A fight is about to start (<paramref name="fightStart"/>; false for one resumed from a reload): when the page opens
        /// over it (<see cref="OpensAt"/>), the save is marked read and the fight is held until <see cref="Close"/>. Returns
        /// whether it opens. The caller writes the save.
        /// </summary>
        public bool OpenAtFightStart(TrialSave save, bool fightStart)
        {
            if (!OpensAt(save, fightStart)) return false;
            save.GuideRead = true;
            Holding = true;
            return true;
        }

        /// <summary>The page closed (or its fight went away): the fight may start. Returns whether one was held.</summary>
        public bool Close()
        {
            bool was = Holding;
            Holding = false;
            return was;
        }
    }
}
