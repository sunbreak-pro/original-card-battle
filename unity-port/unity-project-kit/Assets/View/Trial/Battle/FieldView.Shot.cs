// The shot of a 派生技 on the scene: the backdrop, the floor with the figures and the light of the blows come nearer together
// (ChainShot holds the values), and the numbers that stand by the figures make way for it.
using Trial.Kit;

namespace Trial.Battle
{
    public sealed partial class FieldView
    {
        private readonly ChainShot _shot = new ChainShot();
        private bool _chainWaits, _shotDrawn;

        /// <summary>The 派生技 announced last begins, and lands in `blowMs`; its later blows do not come near again.</summary>
        private void ComeNear(float blowMs)
        {
            if (!_chainWaits) return;
            _chainWaits = false;
            if (!CssTime.ReducedMotion && !_env.Settings.ShortFx) _shot.Start(blowMs);
        }

        private void StepShot(float ms)
        {
            _shot.Step(ms);
            bool near = _shot.Amount > 0f;
            if (!near && !_shotDrawn) return;
            _shotDrawn = near;
            Lay(_backdrop.Node);
            Lay(_fieldLayer);
            Lay(_env.Layer.Fx ? _env.Layer.Node(BattleLayer.Fx) : null);
            _backdrop.Darken(ChainShot.Dark * _shot.Amount);
            if (_env.Layer.ByFigures) UiNode.Of(_env.Layer.ByFigures).Opacity = 1f - _shot.Amount;
        }

        public StagePoint Seen(StagePoint at) => _shotDrawn ? _shot.Seen(at) : at;

        private void Lay(UiNode node)
        {
            if (!node) return;
            node.SetOrigin(ChainShot.CentreX / L.W, ChainShot.CentreY / L.H);
            node.PropScale = _shot.Zoom;
            node.PropTranslateY = _shot.Shift;
        }
    }
}
