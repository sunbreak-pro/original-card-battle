// The frame samples of the Editor's frame meter (Trial.Kit's FrameStats, #789) and the sums written from them. The
// meter itself needs the engine (ProfilerRecorder, the graphics); the arithmetic and the CSV text live here,
// engine-free, so dotnet tests them. The columns are arrays allocated once, so recording a frame allocates nothing:
// the meter must not add the garbage it measures.
//
// Missing values are NaN (a metric this Editor does not have, or a frame without a sample); the sums skip them and
// a column with no value at all is written "n/a". Percentiles are nearest-rank, so p95 is a frame that happened.
using System;
using System.Globalization;
using System.Text;

namespace Trial.Geometry
{
    public sealed class FrameSeries
    {
        /// <summary>The kinds of graphic the mesh counters tell apart, in column order.</summary>
        public static readonly string[] KindNames = { "box", "path", "text", "other" };

        public const int Kinds = 4;

        /// <summary>A frame over this many ms is a hitch (two 60 Hz frames).</summary>
        public const double HitchMs = 33.0;

        public readonly int Capacity;
        public readonly string[] MarkerNames;

        /// <summary>The time between frames (unscaled delta time), ms.</summary>
        public readonly double[] FrameMs;
        /// <summary>The main thread's time in the frame, ms.</summary>
        public readonly double[] MainMs;
        public readonly double[] GcBytes;
        public readonly double[] Batches;
        public readonly double[] SetPass;
        /// <summary>[marker][frame]: the summed time of each marker in the frame, ms.</summary>
        public readonly double[][] MarkerMs;
        /// <summary>[kind][frame]: graphics that sent their vertices again (a recolour included).</summary>
        public readonly int[][] Repaints;
        /// <summary>[kind][frame]: graphics that built their shape again.</summary>
        public readonly int[][] Rebuilds;

        private readonly double[] _scratch;

        public int Count { get; private set; }

        /// <summary>Frames that came after the series was full.</summary>
        public int Dropped { get; private set; }

        public bool Full => Count >= Capacity;

        public FrameSeries(int capacity, string[] markerNames)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
            MarkerNames = markerNames ?? new string[0];
            FrameMs = new double[capacity];
            MainMs = new double[capacity];
            GcBytes = new double[capacity];
            Batches = new double[capacity];
            SetPass = new double[capacity];
            MarkerMs = new double[MarkerNames.Length][];
            for (int m = 0; m < MarkerMs.Length; m++) MarkerMs[m] = new double[capacity];
            Repaints = new int[Kinds][];
            Rebuilds = new int[Kinds][];
            for (int k = 0; k < Kinds; k++)
            {
                Repaints[k] = new int[capacity];
                Rebuilds[k] = new int[capacity];
            }
            _scratch = new double[capacity];
        }

        /// <summary>The row of the next frame, or −1 when the series is full (the frame is counted in Dropped).</summary>
        public int Add()
        {
            if (Full)
            {
                Dropped++;
                return -1;
            }
            return Count++;
        }

        public void Clear()
        {
            Count = 0;
            Dropped = 0;
        }

        // ---- the summary row -------------------------------------------------------------------------------------

        public string SummaryHeader()
        {
            var sb = new StringBuilder();
            sb.Append("label,started,screen,frames,dropped,frame_ms_mean,frame_ms_p95,frame_over_33ms,");
            sb.Append("main_ms_mean,main_ms_p95,main_ms_p99,main_ms_max,main_over_33ms,");
            sb.Append("gc_kb_mean,gc_kb_max,batches_mean,setpass_mean");
            foreach (string k in KindNames) sb.Append(",repaint_").Append(k).Append("_mean");
            sb.Append(",repaint_all_mean,repaint_all_max");
            foreach (string k in KindNames) sb.Append(",rebuild_").Append(k).Append("_mean");
            sb.Append(",rebuild_all_mean,rebuild_all_max");
            foreach (string m in MarkerNames)
            {
                sb.Append(',').Append(FrameMath.Csv(m + "_ms_mean"));
                sb.Append(',').Append(FrameMath.Csv(m + "_ms_max"));
            }
            return sb.ToString();
        }

        public string SummaryRow(string label, string started, string screen)
        {
            int n = Count;
            var sb = new StringBuilder();
            sb.Append(FrameMath.Csv(label)).Append(',').Append(FrameMath.Csv(started)).Append(',').Append(FrameMath.Csv(screen));
            sb.Append(',').Append(n.ToString(CultureInfo.InvariantCulture));
            sb.Append(',').Append(Dropped.ToString(CultureInfo.InvariantCulture));
            Cell(sb, FrameMath.Mean(FrameMs, n));
            Cell(sb, FrameMath.Percentile(FrameMs, n, 95, _scratch));
            CountCell(sb, FrameMs, n);
            Cell(sb, FrameMath.Mean(MainMs, n));
            Cell(sb, FrameMath.Percentile(MainMs, n, 95, _scratch));
            Cell(sb, FrameMath.Percentile(MainMs, n, 99, _scratch));
            Cell(sb, FrameMath.Max(MainMs, n));
            CountCell(sb, MainMs, n);
            Cell(sb, FrameMath.Mean(GcBytes, n) / 1024.0);
            Cell(sb, FrameMath.Max(GcBytes, n) / 1024.0);
            Cell(sb, FrameMath.Mean(Batches, n));
            Cell(sb, FrameMath.Mean(SetPass, n));
            KindCells(sb, Repaints, n);
            KindCells(sb, Rebuilds, n);
            for (int m = 0; m < MarkerMs.Length; m++)
            {
                Cell(sb, FrameMath.Mean(MarkerMs[m], n));
                Cell(sb, FrameMath.Max(MarkerMs[m], n));
            }
            return sb.ToString();
        }

        private static void Cell(StringBuilder sb, double v) => sb.Append(',').Append(FrameMath.Num(v));

        // a column without a single value is "n/a", not 0: the metric was not read
        private static void CountCell(StringBuilder sb, double[] v, int n)
        {
            if (double.IsNaN(FrameMath.Max(v, n))) sb.Append(",n/a");
            else sb.Append(',').Append(FrameMath.CountAbove(v, n, HitchMs).ToString(CultureInfo.InvariantCulture));
        }

        private static void KindCells(StringBuilder sb, int[][] perKind, int n)
        {
            for (int k = 0; k < Kinds; k++) Cell(sb, FrameMath.Mean(perKind[k], n));
            long sum = 0;
            int max = 0;
            for (int i = 0; i < n; i++)
            {
                int all = 0;
                for (int k = 0; k < Kinds; k++) all += perKind[k][i];
                sum += all;
                if (all > max) max = all;
            }
            Cell(sb, n > 0 ? (double)sum / n : double.NaN);
            Cell(sb, n > 0 ? max : double.NaN);
        }

        // ---- the frame rows --------------------------------------------------------------------------------------

        public string FramesHeader()
        {
            var sb = new StringBuilder("frame,frame_ms,main_ms,gc_bytes,batches,setpass");
            foreach (string m in MarkerNames) sb.Append(',').Append(FrameMath.Csv(m + "_ms"));
            foreach (string k in KindNames) sb.Append(",repaint_").Append(k);
            foreach (string k in KindNames) sb.Append(",rebuild_").Append(k);
            return sb.ToString();
        }

        /// <summary>The header and one line per recorded frame, each ending in "\n".</summary>
        public void WriteFrames(StringBuilder sb)
        {
            sb.Append(FramesHeader()).Append('\n');
            for (int i = 0; i < Count; i++)
            {
                sb.Append(i.ToString(CultureInfo.InvariantCulture));
                Cell(sb, FrameMs[i]);
                Cell(sb, MainMs[i]);
                Cell(sb, GcBytes[i]);
                Cell(sb, Batches[i]);
                Cell(sb, SetPass[i]);
                for (int m = 0; m < MarkerMs.Length; m++) Cell(sb, MarkerMs[m][i]);
                for (int k = 0; k < Kinds; k++) sb.Append(',').Append(Repaints[k][i].ToString(CultureInfo.InvariantCulture));
                for (int k = 0; k < Kinds; k++) sb.Append(',').Append(Rebuilds[k][i].ToString(CultureInfo.InvariantCulture));
                sb.Append('\n');
            }
        }

        /// <summary>One line for the console: the main thread, the hitches, the garbage and the mesh work.</summary>
        public string Describe(string label)
        {
            int n = Count;
            var sb = new StringBuilder();
            sb.Append(label).Append(": ").Append(n.ToString(CultureInfo.InvariantCulture)).Append(" frames");
            if (Dropped > 0) sb.Append(" (+").Append(Dropped.ToString(CultureInfo.InvariantCulture)).Append(" dropped)");
            sb.Append("; main ms mean ").Append(FrameMath.Num(FrameMath.Mean(MainMs, n)));
            sb.Append(" p95 ").Append(FrameMath.Num(FrameMath.Percentile(MainMs, n, 95, _scratch)));
            sb.Append(" p99 ").Append(FrameMath.Num(FrameMath.Percentile(MainMs, n, 99, _scratch)));
            sb.Append(" max ").Append(FrameMath.Num(FrameMath.Max(MainMs, n)));
            sb.Append(", over 33 ms ").Append(FrameMath.CountAbove(MainMs, n, HitchMs).ToString(CultureInfo.InvariantCulture));
            sb.Append("; gc KB mean ").Append(FrameMath.Num(FrameMath.Mean(GcBytes, n) / 1024.0));
            sb.Append(" max ").Append(FrameMath.Num(FrameMath.Max(GcBytes, n) / 1024.0));
            sb.Append("; batches ").Append(FrameMath.Num(FrameMath.Mean(Batches, n)));
            sb.Append(", setpass ").Append(FrameMath.Num(FrameMath.Mean(SetPass, n)));
            sb.Append("; repaint/frame");
            for (int k = 0; k < Kinds; k++) sb.Append(' ').Append(KindNames[k]).Append(' ').Append(FrameMath.Num(FrameMath.Mean(Repaints[k], n)));
            sb.Append("; rebuild/frame");
            for (int k = 0; k < Kinds; k++) sb.Append(' ').Append(KindNames[k]).Append(' ').Append(FrameMath.Num(FrameMath.Mean(Rebuilds[k], n)));
            for (int m = 0; m < MarkerMs.Length; m++)
                sb.Append("; ").Append(MarkerNames[m]).Append(" ms mean ").Append(FrameMath.Num(FrameMath.Mean(MarkerMs[m], n)));
            return sb.ToString();
        }
    }

    public static class FrameMath
    {
        /// <summary>The mean of the first n values, NaN skipped; NaN when none is left.</summary>
        public static double Mean(double[] v, int n)
        {
            double sum = 0;
            int m = 0;
            for (int i = 0; i < n; i++)
            {
                if (double.IsNaN(v[i])) continue;
                sum += v[i];
                m++;
            }
            return m > 0 ? sum / m : double.NaN;
        }

        public static double Mean(int[] v, int n)
        {
            if (n <= 0) return double.NaN;
            long sum = 0;
            for (int i = 0; i < n; i++) sum += v[i];
            return (double)sum / n;
        }

        /// <summary>The largest of the first n values, NaN skipped; NaN when none is left.</summary>
        public static double Max(double[] v, int n)
        {
            double max = double.NaN;
            for (int i = 0; i < n; i++)
            {
                if (double.IsNaN(v[i])) continue;
                if (double.IsNaN(max) || v[i] > max) max = v[i];
            }
            return max;
        }

        /// <summary>How many of the first n values are above limit (NaN is not).</summary>
        public static int CountAbove(double[] v, int n, double limit)
        {
            int c = 0;
            for (int i = 0; i < n; i++)
                if (v[i] > limit) c++;
            return c;
        }

        /// <summary>
        /// The nearest-rank p-th percentile (0 &lt; p ≤ 100) of the first n values, NaN skipped: the value at rank
        /// ceil(p / 100 × count) of the sorted values. scratch holds at least n values and is overwritten.
        /// </summary>
        public static double Percentile(double[] v, int n, double p, double[] scratch)
        {
            if (!(p > 0) || p > 100) throw new ArgumentOutOfRangeException(nameof(p));
            int m = 0;
            for (int i = 0; i < n; i++)
                if (!double.IsNaN(v[i])) scratch[m++] = v[i];
            if (m == 0) return double.NaN;
            Array.Sort(scratch, 0, m);
            // the tolerance keeps 95 % of 20 at rank 19 although 0.95 × 20 is 19.000000000000004 in doubles
            int rank = (int)Math.Ceiling(p / 100.0 * m - 1e-9);
            if (rank < 1) rank = 1;
            if (rank > m) rank = m;
            return scratch[rank - 1];
        }

        /// <summary>A number for a CSV cell: invariant culture, up to 3 decimals, "n/a" for NaN.</summary>
        public static string Num(double v)
        {
            if (double.IsNaN(v)) return "n/a";
            return v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>A CSV field: quoted when it holds a comma, a quote or a line break (quotes doubled).</summary>
        public static string Csv(string s)
        {
            if (s == null) return "";
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        /// <summary>A label as part of a file name: ASCII letters, digits, '-' and '_' kept, the rest '_'.</summary>
        public static string FileSafe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "run";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                sb.Append(ok ? c : '_');
            }
            return sb.ToString();
        }
    }
}
