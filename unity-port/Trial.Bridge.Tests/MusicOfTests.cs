using DungeonCore;
using NUnit.Framework;

namespace Trial.Bridge.Tests
{
    public class MusicOfTests
    {
        [Test]
        public void TheGreatStag_HasItsOwnPiece()
        {
            Assert.That(MusicOf.Fighting(NodeKind.Boss, new[] { "vine_crown_stag" }), Is.EqualTo("bgm_boss_wafu"));
            Assert.That(MusicOf.Fighting(NodeKind.Boss, new[] { "miasma_priest" }), Is.EqualTo("bgm_boss_majestic"));
            Assert.That(MusicOf.Fighting(NodeKind.Battle, new[] { "shadow_hound" }), Is.EqualTo("bgm_battle_strings_slow10"));
            Assert.That(MusicOf.Fighting(NodeKind.Elite, new[] { "shadow_hound" }), Is.EqualTo("bgm_elite"));
        }
    }
}
