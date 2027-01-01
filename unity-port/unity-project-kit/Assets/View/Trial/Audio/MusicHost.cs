// The music: one looping piece at a time, the next fading in as the last fades out. The files are cut to exactly one turn
// of their loop, so Unity's own loop joins them.
using Trial.Audio.Synth;
using UnityEngine;

namespace Trial.Audio
{
    [DisallowMultipleComponent]
    public sealed class MusicHost : MonoBehaviour
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public string Track;
            public float Level, Age;
            public bool Coming;
        }

        private readonly Voice[] _voices = new Voice[2];
        private int _now;
        private float _gain = 1f;

        /// <summary>The piece that plays or comes in, or null.</summary>
        public string Track { get; private set; }

        public static MusicHost Create(GameObject host, double volume)
        {
            var m = host.AddComponent<MusicHost>();
            m.SetVolume(volume);
            for (int i = 0; i < m._voices.Length; i++)
            {
                AudioSource s = host.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.spatialBlend = 0f;
                s.priority = 0;
                s.volume = 0f;
                s.bypassReverbZones = true;
                m._voices[i] = new Voice { Source = s };
            }
            return m;
        }

        public void SetVolume(double volume) => _gain = (float)MusicRules.Gain(volume);

        /// <summary>Changes to this piece; null fades to silence, and the piece already playing goes on.</summary>
        public void Play(string track)
        {
            if (track == Track) return;
            Track = track;
            foreach (Voice v in _voices) v.Coming = false;
            if (track == null) return;
            AudioClip clip = RecordedSounds.Load(track);
            if (!clip) return;
            _now = 1 - _now;
            Voice next = _voices[_now];
            next.Source.Stop();
            next.Source.clip = clip;
            next.Track = track;
            next.Level = 0f;
            next.Age = 0f;
            next.Coming = true;
            next.Source.volume = 0f;
            next.Source.Play();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (Voice v in _voices)
            {
                if (v == null || !v.Source || !v.Source.clip) continue;
                v.Level = Mathf.MoveTowards(v.Level, v.Coming ? 1f : 0f, dt / (float)(v.Coming ? MusicRules.FadeIn : MusicRules.FadeOut));
                v.Age += dt;
                v.Source.volume = v.Level * _gain * (float)MusicRules.Swell(v.Track, v.Age);
                if (v.Coming || v.Level > 0f) continue;
                v.Source.Stop();
                v.Source.clip = null;
            }
        }
    }
}
