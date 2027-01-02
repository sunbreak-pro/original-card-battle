// The techniques' motions of the hero (TechniqueMotions, FigureRig): where the prototype's rig puts his parts at a moment.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;

namespace Depiction.Tests
{
    public class TechniqueMotionTests
    {
        private const float Frame = 1f / 240f;

        // motion, frames of 1/240 s, then x y of the sword's tip, the front elbow, the face and the front knee (command-battle/game/rig.js)
        private static readonly string[] Prototype =
        {
            "kesa 68 465.8 123.5 680.3 859.6 753.3 597.8 786.5 1141.4",
            "kesa 88 1382.0 1166.0 897.5 854.8 812.2 625.2 819.3 1154.9",
            "kesa 113 902.6 1586.2 853.2 928.3 826.0 642.6 824.6 1155.9",
            "sweep 71 415.0 902.2 614.9 870.9 610.5 608.1 743.5 1156.4",
            "sweep 89 1219.5 851.1 828.7 854.0 724.0 626.3 789.7 1157.4",
            "sweep 114 1433.4 837.4 845.5 786.8 738.0 627.3 795.6 1158.1",
            "throw 57 76.7 295.8 584.6 792.4 566.9 539.6 706.6 1133.9",
            "throw 71 66.4 462.6 826.7 688.9 732.4 563.0 755.4 1152.1",
            "throw 86 56.2 488.3 843.4 713.9 740.2 567.6 759.5 1152.1",
            "leap 41 467.7 184.0 715.5 844.0 647.2 574.0 716.6 1141.4",
            "leap 53 630.2 -50.1 678.3 627.8 571.5 379.8 710.0 980.6",
            "leap 96 999.2 113.1 720.7 632.7 600.9 395.9 760.2 884.2",
            "f_moon 187 -88.3 1074.5 515.8 737.6 570.1 779.9 249.9 362.0",
            "f_moon 226 1474.2 1390.2 890.4 1008.3 813.9 814.1 817.4 1178.6",
            "f_moon 278 1439.2 1447.1 888.0 1016.1 817.8 811.3 815.1 1174.5",
            "f_spin 70 979.9 835.4 647.2 791.2 565.8 602.7 649.6 1156.5",
            "f_spin 96 425.3 844.0 522.8 785.2 545.2 608.1 526.0 1157.3",
            "f_spin 125 1421.2 837.1 834.7 783.5 716.1 618.3 794.6 1157.8",
            "rise 44 919.8 1445.6 749.4 888.9 706.0 606.2 774.7 1155.3",
            "rise 56 1209.9 202.4 643.4 612.6 664.7 525.1 769.9 1153.4",
            "rise 112 662.4 -145.5 479.9 611.1 528.8 444.3 727.7 994.0",
            "g_hien 134 1215.2 574.5 645.2 546.4 678.1 281.1 776.6 795.3",
            "g_hien 149 1540.5 1017.2 869.1 776.3 855.3 676.1 871.5 1158.1",
            "g_hien 192 1540.6 1006.4 875.5 771.9 856.9 671.7 873.6 1157.9",
            "g_storm 108 1325.2 841.1 769.1 787.0 638.4 606.0 757.2 1157.1",
            "g_storm 139 176.4 845.9 456.7 783.3 519.6 609.6 468.0 1157.5",
            "g_storm 178 1423.8 833.6 837.6 783.4 722.0 619.8 794.8 1157.9",
            "fang 53 1228.3 752.8 670.9 975.3 764.3 703.9 779.0 1150.4",
            "fang 72 1394.2 701.3 837.1 917.7 765.4 650.0 814.4 1157.9",
            "fang 106 1528.2 681.0 814.9 752.1 806.0 660.3 839.9 1159.8",
            "drop 80 792.2 15.5 543.5 734.2 604.4 548.8 740.2 1115.3",
            "drop 94 1303.2 1459.6 885.9 922.4 804.3 755.6 811.2 1175.7",
            "drop 145 1284.7 1441.3 874.7 897.0 788.6 721.1 804.9 1167.0",
            "spark 36 940.9 1335.8 675.2 859.2 659.6 578.7 744.0 1154.2",
            "spark 48 445.5 12.6 584.5 648.6 616.7 550.5 754.6 1153.2",
            "spark 89 1426.5 797.8 801.4 707.7 711.7 611.4 797.7 1161.2",
        };

        [TestCaseSource(nameof(Prototype))]
        public void TheParts_AreWhereThePrototypePutsThem(string row)
        {
            string[] words = row.Split(' ');
            float[] n = words.Skip(1).Select(w => float.Parse(w, CultureInfo.InvariantCulture)).ToArray();
            var rig = new FigureRig();
            rig.Act(words[0]);
            for (int i = 1; i <= (int)n[0]; i++) rig.Step(Frame, i * Frame, 0f, 0f);
            void Near(int part, float x, float y, int at)
            {
                SwayPoint p = rig.Moved(part, new SwayPoint(x, y));
                Assert.That(p.X, Is.EqualTo(n[at]).Within(3f), "x at " + at);
                Assert.That(p.Y, Is.EqualTo(n[at + 1]).Within(3f), "y at " + at);
            }
            Near(FigureRig.Sword, 426f, 98f, 1);
            Near(FigureRig.ForearmR, 660f, 752f, 3);
            Near(FigureRig.Head, 580f, 510f, 5);
            Near(FigureRig.Body, 640f, 1150f, 7);
        }

        [Test]
        public void AMotionOfSeveralCuts_MeetsTheFirstOnTheBeat_AndRunsThroughTheRest()
        {
            foreach (string id in TechniqueMotions.Ids.Where(i => TechniqueMotions.CutsOf(i).Count > 0))
            {
                IReadOnlyList<float> cuts = TechniqueMotions.CutsOf(id);
                var rig = new FigureRig();
                rig.Attack(id, 0.24f, true);
                for (int i = 1; i <= 24; i++) rig.Step(0.01f, i * 0.01f, 0f, 0f);
                Assert.That(rig.Played, Is.EqualTo(cuts[0]).Within(0.03f), id);
                float rest = cuts[cuts.Count - 1] - cuts[0];
                for (int i = 0; i < (int)Math.Round(rest * 100f); i++) rig.Step(0.01f, 0f, 0f, 0f);
                Assert.That(rig.Played, Is.EqualTo(cuts[cuts.Count - 1]).Within(0.04f), id + ": still moving at its last cut");
                Assert.That(cuts, Is.Ordered, id);
            }
        }

        [Test]
        public void EveryMotion_MeetsTheBlowOnTheBeat_HoldsAndGoesHome()
        {
            foreach (string id in TechniqueMotions.Ids)
            {
                var rig = new FigureRig();
                rig.Attack(id, 0.24f);
                for (int i = 1; i <= 480; i++) rig.Step(Frame, i * Frame, 0f, 0f);
                Assert.That(rig.Moving, Is.True, id + " holds its last pose");
                rig.SendHome();
                for (int i = 1; i <= 480 && rig.Moving; i++) rig.Step(Frame, 2f + i * Frame, 0f, 0f);
                Assert.That(rig.Moving, Is.False, id);
                SwayPoint tip = rig.Moved(FigureRig.Sword, new SwayPoint(426f, 98f));
                Assert.That(Math.Abs(tip.X - 426f) + Math.Abs(tip.Y - 98f), Is.LessThan(6f), id + " ends in the stance");
            }
        }

        private static DepictionEvent Technique(string id, params Cue[] cues) =>
            new DepictionEvent { Kind = DepictionEventKind.PlayCard, Technique = true, CardId = id, Cues = cues.ToList() };

        private static Cue Walk(int to) => new Cue { Kind = CueKind.RangeSwitch, Target = UnitSide.Player, PlayerCellAfter = to, CellsMoved = 1 };

        [Test]
        public void AnEvent_IsMadeInTheMotionOfItsTechniqueOrChain()
        {
            var blow = new Cue { Kind = CueKind.Slash, Target = UnitSide.Enemy };
            Assert.That(TechniqueMotions.For(Technique("kesa", blow), 3), Is.EqualTo(("kesa", false)));
            Assert.That(TechniqueMotions.For(Technique("c_split", blow), 3), Is.EqualTo(("f_split", false)), "the learned technique moves as its chain");
            Assert.That(TechniqueMotions.For(Technique("calm"), 3), Is.EqualTo(("calm", true)), "no blow: it plays at once");
            Assert.That(TechniqueMotions.For(Technique("ford", Walk(2)), 3).Motion, Is.EqualTo("ford_b"));
            Assert.That(TechniqueMotions.For(Technique("ford", Walk(4)), 3).Motion, Is.EqualTo("ford"));
            Assert.That(TechniqueMotions.For(Technique("divert"), 3).Motion, Is.EqualTo("divert"));
            Assert.That(TechniqueMotions.For(Technique("divert", Walk(1)), 3).Motion, Is.EqualTo("divert_x"), "driven back by what cannot be pushed");
            Assert.That(TechniqueMotions.For(Technique("surge", blow, Walk(1)), 3), Is.EqualTo(("surge_x", false)));
            var chain = new DepictionEvent { Kind = DepictionEventKind.Chain, ChainId = "c_moon", Cues = new System.Collections.Generic.List<Cue> { blow } };
            Assert.That(TechniqueMotions.For(chain, 3), Is.EqualTo(("f_moon", false)));
            var card = new DepictionEvent { Kind = DepictionEventKind.PlayCard, CardId = "kesa", Cues = new System.Collections.Generic.List<Cue> { blow } };
            Assert.That(TechniqueMotions.For(card, 3).Motion, Is.Null);
        }
    }
}
