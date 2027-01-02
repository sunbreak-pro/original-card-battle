// How the blows of one technique or chain of the command battle play: within its one motion, each cut as the blade comes round
// again (TechniqueMotions.CutsOf), on every enemy it reaches at once. From the prototype (command-battle/game: game.js perform).
using System;
using System.Collections.Generic;

namespace Depiction
{
    public sealed class CutRun
    {
        /// <summary>The picture stands still this long as a cut lands that another one follows.</summary>
        public const float PauseMs = 26f;

        /// <summary>The time from cut to cut of a motion that does not say when they land.</summary>
        private const float EvenMs = 80f;

        private readonly HashSet<Cue> _cues = new HashSet<Cue>();

        /// <summary>The player's blow on each enemy.</summary>
        public IReadOnlyList<Cue> Swings { get; }

        /// <summary>The last cue of the blows: what follows it comes after the run.</summary>
        public Cue Last { get; private set; }

        public string Motion { get; }
        public bool Throws { get; }

        /// <summary>How many cuts land on the enemy that takes the most.</summary>
        public int Count { get; }

        /// <summary>The motion's own cuts land, not its one blow.</summary>
        public bool Several => Count > 1;

        private CutRun(string id, List<Cue> swings, int count)
        {
            Motion = TechniqueMotions.NameOf(id);
            Throws = TechniqueMotions.Throws(id);
            Swings = swings;
            Count = count;
        }

        /// <summary>The run of this event, or null when its blows are the one swing every other blow is.</summary>
        public static CutRun Of(DepictionEvent ev)
        {
            string id = TechniqueMotions.IdOf(ev);
            if (id == null) return null;
            var swings = new List<Cue>();
            int count = 0;
            foreach (Cue cue in ev.Cues)
            {
                if (cue.Kind != CueKind.Slash || cue.Burst || EffectPlan.AttackerOf(cue) != UnitSide.Player) continue;
                swings.Add(cue);
                count = Math.Max(count, cue.Cuts?.Count ?? 1);
            }
            if (swings.Count == 0 || (swings.Count == 1 && count == 1 && !TechniqueMotions.Throws(id))) return null;
            var run = new CutRun(id, swings, count);
            foreach (Cue swing in swings)
            {
                int at = ev.Cues.IndexOf(swing);
                do run._cues.Add(run.Last = ev.Cues[at++]);
                while (at < ev.Cues.Count && ev.Cues[at].Unit == swing.Unit && ev.Cues[at].Target == UnitSide.Enemy
                    && (ev.Cues[at].Kind == CueKind.GuardBlock || ev.Cues[at].Kind == CueKind.Hit));
            }
            return run;
        }

        /// <summary>The cue is one of the blows, and plays with the first of them.</summary>
        public bool Has(Cue cue) => _cues.Contains(cue);

        /// <summary>From the landing of the cut before until this one lands, the pause of the first included.</summary>
        public float GapMs(int cut)
        {
            IReadOnlyList<float> at = TechniqueMotions.CutsOf(Motion);
            float gap = at.Count > 1 ? at[Math.Min(cut, at.Count - 1)] - at[Math.Min(cut - 1, at.Count - 1)] : 0f;
            return (gap > 0f ? gap * 1000f : EvenMs) + PauseMs;
        }

        /// <summary>From the first landing until the last.</summary>
        public float WholeMs
        {
            get
            {
                float ms = 0f;
                for (int k = 1; k < Count; k++) ms += GapMs(k);
                return ms;
            }
        }

        /// <summary>What the `cut`-th cut leaves on the enemy of this swing, or null when it does not land there.</summary>
        public static CutLanding? LandingOf(DepictionEvent ev, Cue swing, int cut)
        {
            if (swing.Cuts != null) return cut < swing.Cuts.Count ? swing.Cuts[cut] : (CutLanding?)null;
            if (cut > 0) return null;
            if (swing.HpAfter != Cue.Unchanged) return new CutLanding(swing.Amount, swing.HpAfter, Cue.Unchanged, false);
            int guard = Cue.Unchanged, hp = Cue.Unchanged, damage = 0;
            bool blocked = false;
            for (int i = ev.Cues.IndexOf(swing) + 1; i < ev.Cues.Count && ev.Cues[i].Unit == swing.Unit && ev.Cues[i].Target == UnitSide.Enemy; i++)
            {
                Cue cue = ev.Cues[i];
                if (cue.Kind == CueKind.GuardBlock) { guard = cue.GuardAfter; blocked = true; }
                else if (cue.Kind == CueKind.Hit) { hp = cue.HpAfter; damage = cue.Amount; }
                else break;
            }
            return new CutLanding(damage, hp, guard, blocked);
        }
    }
}
