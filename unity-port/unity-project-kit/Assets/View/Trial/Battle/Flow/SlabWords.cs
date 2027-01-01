// Which button's words stand on the slab of the command battle (ui-design-base-v1 §6.9): the one under the pointer, or else the
// technique chosen last. Engine-free; the times are the caller's real ms.
namespace Trial.Battle
{
    public sealed class SlabWords
    {
        /// <summary>The words stay this long after the pointer left a button, so they do not flicker between two.</summary>
        public const float StayMs = 160f;

        /// <summary>A line in hand over a lower button: the words cover the upper row, so a pass does not raise them.</summary>
        public const float RestMs = 250f;

        public sealed class Words
        {
            public readonly string Id;
            public readonly object Of;
            public readonly StageBox Box;

            public Words(string id, object of, StageBox box)
            {
                (Id, Of, Box) = (id, of, box);
            }

            /// <summary>The slab over it covers other buttons.</summary>
            public bool Low => CommandLayout.Low(Box);
        }

        private Words _hovered, _chosen;
        private bool _left;
        private float _due = float.PositiveInfinity;
        private StagePoint _pointer = new StagePoint(-9999f, -9999f);

        /// <summary>What the slab says now; null for no slab.</summary>
        public Words Shown { get; private set; }

        public void Hover(Words words, float now, bool tracing)
        {
            bool had = _hovered != null;
            _hovered = words;
            if (words == null && had && !(_chosen != null && !_left) && !tracing) _due = now + StayMs;
            else Show();
        }

        public void Choose(Words words, float now, bool tracing)
        {
            Words was = _chosen;
            _chosen = words;
            bool same = was != null && words != null && was.Id == words.Id, late = words != null && words.Low && tracing;
            _left = late ? !On(words.Box) : same && _left;
            if (late && was != null && !same && !_left)
            {
                Shown = null;
                _due = now + RestMs;
            }
            else Show();
        }

        /// <summary>The pointer's place. A chosen lower button's words go as soon as it leaves the button.</summary>
        public void Move(StagePoint at, float now, bool tracing)
        {
            _pointer = at;
            if (_chosen == null || !_chosen.Low) return;
            bool left = !On(_chosen.Box);
            if (left == _left) return;
            _left = left;
            if (_hovered != null) return;
            if (left || !tracing) Show();
            else _due = now + RestMs;
        }

        public void Due(float now)
        {
            if (now >= _due) Show();
        }

        public void Clear()
        {
            _hovered = _chosen = null;
            _left = false;
            Show();
        }

        private void Show()
        {
            _due = float.PositiveInfinity;
            Shown = _hovered ?? (_left ? null : _chosen);
        }

        private bool On(StageBox b) => _pointer.X > b.X && _pointer.X < b.X + b.W && _pointer.Y > b.Y && _pointer.Y < b.Y + b.H;
    }
}
