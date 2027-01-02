// The sounds that were recorded rather than synthesised: Resources/Trial/Sound/*.ogg, kept in the Unity repository
// (TRIAL-PORT.md "Recorded sounds and music"). A name with several takes ("slash-1", "slash-2") plays them in turn.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Trial.Audio
{
    internal sealed class RecordedSounds
    {
        private const string Folder = "Trial/Sound/";

        /// <summary>One blow that reaches several enemies asks once for each of them in the same frame; it sounds once.</summary>
        private const double Gap = 0.03;

        private sealed class Takes
        {
            public readonly List<AudioClip> Clips = new List<AudioClip>();
            public int Next;
            public double LastAt = double.NegativeInfinity;
        }

        private readonly Dictionary<string, Takes> _takes = new Dictionary<string, Takes>(StringComparer.Ordinal);

        /// <summary>The clip of this name, looked for once; null when there is none.</summary>
        public static AudioClip Load(string name) => Resources.Load<AudioClip>(Folder + name);

        public bool Has(string name) => Of(name).Clips.Count > 0;

        /// <summary>The take to play now; null inside the gap.</summary>
        public AudioClip Take(string name, double now)
        {
            Takes t = Of(name);
            if (now - t.LastAt < Gap) return null;
            t.LastAt = now;
            AudioClip clip = t.Clips[t.Next];
            t.Next = (t.Next + 1) % t.Clips.Count;
            return clip;
        }

        private Takes Of(string name)
        {
            if (_takes.TryGetValue(name, out Takes t)) return t;
            t = _takes[name] = new Takes();
            AudioClip one = Load(name);
            if (one) t.Clips.Add(one);
            for (int i = 1; !one; i++)
            {
                AudioClip take = Load(name + "-" + i);
                if (!take) break;
                t.Clips.Add(take);
            }
            return t;
        }
    }
}
