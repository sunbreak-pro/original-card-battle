// Where the places of the deeper maps stand on their pictures (battle-visual-v1 §2.5): a cell of the lattice (WoodPlan)
// has its own point of open ground. Layer 1 needs no table, for its trees are alike everywhere (WildLook). The points and curves
// were fitted to the painted grounds by a script, so a repainted ground needs new ones.
using System;
using System.Collections.Generic;
using DungeonCore;

namespace Exploration
{
    internal static class WildLand
    {
        /// <summary>A place's middle by picture, row and column (stage px); null where no place can stand.</summary>
        private static readonly Dictionary<int, (int X, int Y)?[][]> Cells = new Dictionary<int, (int, int)?[][]>
        {
            [2] = new[]
            {
                new (int, int)?[] { (114, 234), (330, 198), (538, 226), (701, 182), (841, 194), (1088, 158), (1228, 226) },
                new (int, int)?[] { (70, 330), (262, 338), (486, 366), (621, 334), (845, 394), (1048, 366), (1280, 398) },
                new (int, int)?[] { (94, 559), (338, 531), (486, 563), (729, 551), (881, 551), (1060, 499), (1248, 515) },
                new (int, int)?[] { (114, 727), (258, 687), (534, 671), (681, 643), (893, 703), (1056, 711), (1252, 683) },
                new (int, int)?[] { (86, 892), (342, 888), (430, 852), (649, 892), (897, 864), (1112, 828), (1248, 848) },
            },
            [3] = new[]
            {
                new (int, int)?[] { null, (280, 245), (478, 192), (673, 192), (865, 192), (1050, 195), (1217, 200) },
                new (int, int)?[] { (113, 468), (290, 370), (500, 405), (657, 368), (862, 505), (1023, 355), (1192, 467) },
                new (int, int)?[] { (97, 660), (290, 516), (470, 655), (672, 610), (853, 660), (1060, 630), (1240, 580) },
                new (int, int)?[] { (105, 835), (297, 835), (483, 835), (672, 850), (842, 835), (1000, 815), (1220, 825) },
            },
            [4] = new[]
            {
                new (int, int)?[] { (95, 158), (325, 166), (595, 218), (801, 158), (1091, 158), (1249, 178) },
                new (int, int)?[] { (91, 398), (333, 434), (531, 410), (789, 406), (1059, 442), (1241, 410) },
                new (int, int)?[] { (87, 629), (317, 629), (539, 653), (833, 597), (1027, 569), (1269, 625) },
                new (int, int)?[] { (115, 860), (381, 796), (567, 872), (757, 872), (1003, 876), (1277, 824) },
            },
            [5] = new[]
            {
                new (int, int)?[] { (87, 182), (277, 262), (559, 206), (773, 190), (995, 230), (1281, 246) },
                new (int, int)?[] { null, (329, 350), (559, 410), (785, 386), (1015, 442), (1261, 450) },
                new (int, int)?[] { (95, 637), (313, 685), (655, 720), (815, 512), null, null },
                new (int, int)?[] { null, null, (560, 855), (735, 825), null, null },
            },
            [6] = new[]
            {
                new (int, int)?[] { (98, 192), (462, 228), (641, 224), (869, 204), (1240, 288) },
                new (int, int)?[] { (98, 484), (406, 448), (585, 480), (933, 500), (1232, 396) },
                new (int, int)?[] { (142, 898), (362, 878), (629, 802), (961, 850), (1248, 850) },
            },
        };

        /// <summary>The caves of layer 3 leave a path no straight way: the two controls of each one's curve, from the left or upper cell.</summary>
        private static readonly Dictionary<((int, int), (int, int)), (int X1, int Y1, int X2, int Y2)> Bends = new Dictionary<((int, int), (int, int)), (int, int, int, int)>
        {
            [((1, 0), (2, 0))] = (344, 253, 401, 141),
            [((1, 0), (1, 1))] = (283, 299, 287, 349),
            [((2, 0), (3, 0))] = (536, 208, 614, 208),
            [((2, 0), (2, 1))] = (474, 383, 460, 274),
            [((3, 0), (4, 0))] = (765, 199, 707, 197),
            [((3, 0), (3, 1))] = (655, 310, 663, 280),
            [((4, 0), (5, 0))] = (921, 209, 995, 210),
            [((4, 0), (4, 1))] = (927, 394, 855, 214),
            [((5, 0), (6, 0))] = (1094, 269, 1117, 237),
            [((5, 0), (5, 1))] = (1042, 259, 1031, 323),
            [((6, 0), (6, 1))] = (999, 260, 1173, 446),
            [((0, 1), (1, 1))] = (245, 367, 196, 409),
            [((0, 1), (0, 2))] = (108, 506, 137, 614),
            [((1, 1), (2, 1))] = (335, 362, 358, 257),
            [((1, 1), (1, 2))] = (406, 560, 292, 524),
            [((2, 1), (2, 2))] = (489, 520, 486, 612),
            [((3, 1), (3, 2))] = (658, 560, 650, 439),
            [((4, 1), (5, 1))] = (845, 337, 931, 293),
            [((4, 1), (4, 2))] = (859, 568, 856, 630),
            [((5, 1), (6, 1))] = (1109, 322, 1134, 442),
            [((6, 1), (6, 2))] = (1206, 517, 1172, 448),
            [((0, 2), (0, 3))] = (95, 711, 53, 759),
            [((1, 2), (2, 2))] = (390, 539, 342, 565),
            [((2, 2), (3, 2))] = (590, 689, 492, 681),
            [((2, 2), (2, 3))] = (479, 753, 482, 841),
            [((3, 2), (4, 2))] = (781, 617, 748, 627),
            [((3, 2), (3, 3))] = (600, 790, 639, 796),
            [((4, 2), (5, 2))] = (907, 674, 958, 718),
            [((5, 2), (6, 2))] = (1114, 631, 1186, 611),
            [((5, 2), (5, 3))] = (1039, 710, 1076, 589),
            [((6, 2), (6, 3))] = (1155, 738, 1219, 828),
            [((0, 3), (1, 3))] = (209, 828, 139, 826),
            [((1, 3), (2, 3))] = (353, 851, 427, 851),
            [((2, 3), (3, 3))] = (582, 819, 598, 844),
            [((3, 3), (4, 3))] = (758, 860, 758, 865),
            [((4, 3), (5, 3))] = (903, 949, 984, 824),
            [((5, 3), (6, 3))] = (1283, 844, 1176, 839),
        };

        /// <summary>The dial of layer 7, the star chart: its middle, the steps of its cells, and how far a star may stand off its cell's middle.</summary>
        private const float DialX = 655f, DialY = 548f, DialStepX = 150f, DialStepY = 142f, DialOff = 10f;

        /// <summary>How far a place may stand off its point of a deeper map. In the caves of layer 3 it stands on it: the paths are fitted.</summary>
        private const float OffX = 6f, OffY = 5f;

        /// <summary>A cell's point on a deeper map.</summary>
        public static MapPoint CellAt(WoodPlan plan, int x, int y)
        {
            if (plan.Picture == StarChart) return new MapPoint(DialX + DialStepX * (x - plan.Columns / 2), DialY + DialStepY * (y - plan.Rows / 2));
            (int X, int Y) at = Cells[plan.Picture][y][x] ?? throw new ArgumentException($"no place can stand in cell ({x}, {y}) of picture {plan.Picture}");
            return new MapPoint(at.X, at.Y);
        }

        public const int StarChart = 7;

        public static (float X, float Y) OffOf(WoodPlan plan) =>
            plan.Picture == StarChart ? (DialOff, DialOff) : plan.Picture == 3 ? (0f, 0f) : (OffX, OffY);

        /// <summary>The controls of a fitted path between two cells, from the first to the second, or null where any curve will do.</summary>
        public static (MapPoint C1, MapPoint C2)? BendOf(WoodPlan plan, (int X, int Y) from, (int X, int Y) to)
        {
            if (plan.Picture != 3) return null;
            if (Bends.TryGetValue((from, to), out var b)) return (new MapPoint(b.X1, b.Y1), new MapPoint(b.X2, b.Y2));
            if (Bends.TryGetValue((to, from), out b)) return (new MapPoint(b.X2, b.Y2), new MapPoint(b.X1, b.Y1));
            return null;
        }
    }
}
