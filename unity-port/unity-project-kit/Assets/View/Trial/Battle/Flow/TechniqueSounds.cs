// Which recorded sound a technique or a chain makes, and when. The table is the prototype's sound.js
// (/mnt/project-files/command-battle/game); the files are Resources/Trial/Sound/<name>.
using System;
using System.Collections.Generic;
using Depiction;

namespace Trial.Battle
{
    public enum SoundPart
    {
        /// <summary>The wind-up, as the motion starts.</summary>
        Start,
        /// <summary>A blow with another one after it.</summary>
        Early,
        /// <summary>The last blow or the only one, and the moment a technique without a blow takes hold.</summary>
        Blow,
    }

    /// <summary>A recorded sound and its share of the effects volume; no name is silence.</summary>
    public readonly struct RecordedSound
    {
        public readonly string Name;
        public readonly float Gain;

        public RecordedSound(string name, float gain = 1f)
        {
            Name = name;
            Gain = gain;
        }
    }

    public static class TechniqueSounds
    {
        public static readonly HashSet<string> Files = new HashSet<string>((
            "breath c_after c_arc c_crush c_flash c_hilt c_moon c_moon_start c_oni c_pierce c_retreat c_retreat_hit c_shadow c_shadow_hit "
            + "c_split c_swallow c_swallow_hit c_three c_toss c_whirl c_whirl_hit deflect focus g_blaze g_blaze_start g_crag g_crag_hit g_ebb "
            + "g_ebb_hit g_ebb_start g_eclipse g_eclipse_hit g_eclipse_start g_fall g_fall_hit g_fudo g_fudo_start g_heaven g_heaven_start "
            + "g_hien g_hien_hit g_kongo g_kongo_start g_mirror g_mirror_hit g_mirror_start g_sakuya g_sakuya_hit g_sakuya_start g_storm "
            + "g_storm_hit g_sun g_sun_hit g_sun_start iron kesa knot knot_start leap over parry pommel rise shadow sweep throw thrust trip "
            + "walk yield yield_start").Split(' '), StringComparer.Ordinal);

        /// <summary>A technique without a file of its own borrows a near one (sound.js LIKE).</summary>
        private static readonly IReadOnlyDictionary<string, string> Like = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["remain"] = "yield", ["veil"] = "parry", ["duck"] = "walk", ["brush"] = "deflect", ["brace"] = "iron", ["draw"] = "yield",
            ["skip"] = "throw", ["still"] = "breath", ["divert"] = "deflect", ["surge"] = "sweep", ["wade"] = "yield", ["calm"] = "iron", ["step"] = "shadow", ["kindle"] = "focus",
            ["close"] = "walk", ["press"] = "knot", ["sew"] = "shadow", ["root"] = "iron", ["ford"] = "yield", ["flurry"] = "sweep",
            ["fang"] = "thrust", ["haze"] = "leap", ["drop"] = "over", ["rain"] = "throw", ["float"] = "yield", ["eddy"] = "deflect",
            ["spark"] = "rise", ["scorch"] = "focus", ["ember"] = "parry",
        };

        /// <summary>Recorded about 6 dB above the others (sound.js STRONG; the level Koudai-san found right on 2027-01-01).</summary>
        private static readonly HashSet<string> Loud = new HashSet<string>((
            "c_shadow c_swallow c_whirl c_arc c_moon g_eclipse g_sakuya g_hien g_fall g_storm g_ebb g_mirror g_crag g_fudo g_kongo g_blaze g_sun").Split(' '),
            StringComparer.Ordinal);

        private const float LoudGain = 0.75f;

        /// <summary>The sound of this part, or none when it has no recording.</summary>
        public static RecordedSound Of(string id, SoundPart part)
        {
            if (id == null) return default;
            if (Like.TryGetValue(id, out string near)) id = near;
            string file = part == SoundPart.Start ? id + "_start" : part == SoundPart.Early ? id + "_hit" : id;
            return Files.Contains(file) ? new RecordedSound("tech_" + file, Loud.Contains(id) ? LoudGain : 1f) : default;
        }

        /// <summary>A blow that has no recording of its own sounds as its weapon does (sound.js P).</summary>
        public static RecordedSound Common(StrikeSystem system, bool strong)
        {
            switch (system)
            {
                case StrikeSystem.Thrust: return new RecordedSound("thrust", strong ? 1f : 0.9f);
                case StrikeSystem.Strike: return new RecordedSound("blunt", strong ? 1f : 0.9f);
                default: return new RecordedSound(strong ? "slash_big" : "slash");
            }
        }

        /// <summary>The recording that stands in for a card battle's sound of this name; none keeps that sound.</summary>
        public static RecordedSound InsteadOf(string name)
        {
            switch (name)
            {
                case "hitBody": return new RecordedSound("hurt");
                case "hitGuard": return new RecordedSound("block", 0.8f);
                default: return default;
            }
        }
    }

    /// <summary>The blows of one technique or chain as its event plays them, so each sounds as the early or the last one.</summary>
    public sealed class TechniqueVoice
    {
        private readonly string _id;
        private readonly bool _eachLast;
        private int _left;

        /// <summary>null for an event that is neither.</summary>
        public static TechniqueVoice Of(DepictionEvent ev)
        {
            string id = TechniqueMotions.IdOf(ev);
            return id == null ? null : new TechniqueVoice(id, ev);
        }

        private TechniqueVoice(string id, DepictionEvent ev)
        {
            _id = id;
            var struck = new HashSet<int>();
            bool again = false;
            foreach (Cue cue in ev.Cues)
            {
                if (cue.Kind != CueKind.Slash || EffectPlan.AttackerOf(cue) != UnitSide.Player) continue;
                _left++;
                again |= !struck.Add(cue.Unit);
            }
            Strikes = _left > 0;
            _eachLast = !again;   // one blow that reaches several enemies
        }

        public bool Strikes { get; }

        /// <summary>Its own sound plays, so the sounds of the Guard and the breath it gives stay silent.</summary>
        public bool Tells => !Strikes && Settled().Name != null;

        public RecordedSound Start() => TechniqueSounds.Of(_id, SoundPart.Start);

        /// <summary>What a technique that strikes no one sounds like, at its motion's blow.</summary>
        public RecordedSound Settled() => TechniqueSounds.Of(_id, SoundPart.Blow);

        public RecordedSound NextBlow(StrikeSystem system, bool strong)
        {
            _left--;
            return Cut(_eachLast || _left <= 0, system, strong);
        }

        /// <summary>One cut of a run (CutRun), whatever number of enemies it lands on.</summary>
        public RecordedSound Cut(bool last, StrikeSystem system, bool strong)
        {
            RecordedSound own = TechniqueSounds.Of(_id, last ? SoundPart.Blow : SoundPart.Early);
            return own.Name != null ? own : TechniqueSounds.Common(system, strong);
        }
    }
}
