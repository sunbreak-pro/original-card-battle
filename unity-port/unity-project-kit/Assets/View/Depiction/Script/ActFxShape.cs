// The shapes of the particles an enemy's motion throws (ActFxKind from Leaf on), painted beside FigureAura's soft ones.
using System;

namespace Depiction
{
    internal static class ActFxShape
    {
        /// <summary>How dense the shape is at (u, v), each −1..1 from its middle.</summary>
        public static float Density(ActFxKind kind, float u, float v)
        {
            double x = u, y = v, d = Math.Sqrt(x * x + y * y);
            switch (kind)
            {
                case ActFxKind.Flash: return (float)Math.Min(1.0, 1.5 * (1.0 - Smooth(0.1, 1.0, d)));
                case ActFxKind.Streak: return (float)((1.0 - Smooth(0.2, 1.0, Math.Abs(y))) * (1.0 - Smooth(0.2, 1.0, Math.Abs(x))));
                case ActFxKind.Gust:
                {
                    // Two bowed lines of wind, the lower one stronger
                    double bow = y + 0.55 * x * x - 0.2;
                    double wind = Math.Exp(-bow * bow * 60.0) * (1.0 - Smooth(0.3, 0.95, Math.Abs(x))) + 0.5 * Math.Exp(-(bow + 0.45) * (bow + 0.45) * 90.0) * (1.0 - Smooth(0.1, 0.7, Math.Abs(x)));
                    return (float)(wind * (1.0 - Smooth(0.85, 1.0, Math.Abs(y))));
                }
                case ActFxKind.Ring:
                    return (float)Math.Min(1.0, Line(d - 0.84, 0.03) + 0.35 * Line(d - 0.84, 0.075) + 0.18 * Line(d - 0.84, 0.12));
                case ActFxKind.Arc:
                {
                    // A swept third of a ring, thin and faint at its tail
                    double at = Math.Atan2(y, x);
                    if (at < 0.0 || at > 1.8) return 0f;
                    double s = at / 1.8;
                    return (float)(s * Line(d - 0.84, 0.01 + 0.075 * s) * (1.0 - Smooth(0.95, 1.0, s)));
                }
                case ActFxKind.Leaf:
                {
                    // Its lower half lies in the shade.
                    double edge = Math.Abs(y) - 0.46 * (1.0 - x * x / (0.875 * 0.875));
                    return Math.Abs(x) >= 0.875 ? 0f : (float)(Edge(edge) * (y > 0.0 ? 0.8 : 1.0) * (1.0 - 0.4 * Line(y, 0.03)));
                }
                case ActFxKind.Petal:
                {
                    double s = Math.Max(0.0, Math.Min(1.0, (x + 0.8) / 1.62));
                    return Math.Abs(x) >= 0.82 ? 0f : (float)Edge(Math.Abs(y) - 0.62 * Math.Pow(s, 0.6) * Math.Pow(1.0 - s, 0.4) * 1.45);
                }
                case ActFxKind.Claw:
                {
                    // Between two bows: pointed at both ends
                    double s = 1.0 - x * x / (0.94 * 0.94);
                    return s <= 0.0 ? 0f : (float)Edge(Math.Abs(y + 0.17 * s) - 0.12 * s);
                }
                case ActFxKind.Shard:
                    return (float)(Inside(x, y, -0.79, 0.29, -0.13, -0.79, 0.79, -0.13, 0.21, 0.62) * (x + y > 0.0 ? 0.7 : 1.0));
                case ActFxKind.Twig:
                    return (float)Math.Max(Math.Max(Stick(x, y, -0.75, 0.12, 0.04, -0.04, 0.13), Stick(x, y, 0.04, -0.04, 0.75, 0.08, 0.13)), Stick(x, y, 0.04, -0.04, 0.42, -0.5, 0.08));
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static double Smooth(double a, double b, double v) => FigureSway.Smooth((float)a, (float)b, (float)v);

        // Whole inside, nothing a pixel and a half outside
        private static double Edge(double outside) => 1.0 - Smooth(-0.02, 0.03, outside);
        private static double Line(double off, double half) => Edge(Math.Abs(off) - half);

        private static double Stick(double x, double y, double ax, double ay, double bx, double by, double half)
        {
            double dx = bx - ax, dy = by - ay, k = Math.Max(0.0, Math.Min(1.0, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)));
            double ex = x - ax - k * dx, ey = y - ay - k * dy;
            return Edge(Math.Sqrt(ex * ex + ey * ey) - half);
        }

        // Of a convex outline given clockwise on the screen
        private static double Inside(double x, double y, params double[] corners)
        {
            double outside = double.MinValue;
            for (int i = 0; i < corners.Length; i += 2)
            {
                int j = (i + 2) % corners.Length;
                double dx = corners[j] - corners[i], dy = corners[j + 1] - corners[i + 1];
                outside = Math.Max(outside, ((x - corners[i]) * dy - (y - corners[i + 1]) * dx) / Math.Sqrt(dx * dx + dy * dy));
            }
            return Edge(outside);
        }
    }
}
