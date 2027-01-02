// The shot of a 派生技 (command_battle_v1 §5.2): the battle comes nearer as the hero winds up and draws back as the blade lands, so
// that a chain is told from the techniques before it. The values are the prototype's (command-battle/game: game.js shoot, SHOT),
// chosen by Koudai-san (2026-12-31): near enough to notice, with the enemies and the floor still on the screen.
using System;

namespace Trial.Battle
{
    public sealed class ChainShot
    {
        /// <summary>How near it comes, round which point of the stage, and how far the picture is let down for it (stage px at a zoom of 2).</summary>
        public const float Near = 1.25f, CentreX = 806f, CentreY = 745f, Down = 210f;

        /// <summary>The backdrop alone is darkened; the figures keep their light.</summary>
        public const float Dark = 0.42f;

        private const float InMs = 220f, ShortInMs = 140f, OutMs = 140f;

        /// <summary>A blow nearer than this leaves no time to come and go before it: the picture draws back after it.</summary>
        private const float LongMs = 380f;

        private float _time, _in, _out;
        private bool _runs;

        /// <summary>0 as the battle is seen otherwise, 1 at the nearest.</summary>
        public float Amount { get; private set; }

        public float Zoom => 1f + (Near - 1f) * Amount;
        public float Shift => (Near - 1f) * Down * Amount;

        /// <summary>Where a point of the scene stands on the screen at this moment of the shot.</summary>
        public StagePoint Seen(StagePoint at) => new StagePoint(CentreX + (at.X - CentreX) * Zoom, CentreY + (at.Y - CentreY) * Zoom + Shift);

        /// <summary>The hero winds up now and lands his blow in `blowMs`.</summary>
        public void Start(float blowMs)
        {
            bool longer = blowMs > LongMs;
            _in = longer ? InMs : Math.Max(1f, Math.Min(ShortInMs, blowMs));
            _out = longer ? blowMs - OutMs : Math.Max(_in, blowMs);
            _time = 0f;
            _runs = true;
        }

        public void Stop()
        {
            _runs = false;
            Amount = 0f;
        }

        public void Step(float ms)
        {
            if (!_runs) return;
            _time += ms;
            Amount = Eased(Math.Min(1f, _time / _in)) * (1f - Eased(Math.Max(0f, Math.Min(1f, (_time - _out) / OutMs))));
            if (_time >= _out + OutMs) Stop();
        }

        private static float Eased(float t) => t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
    }
}
