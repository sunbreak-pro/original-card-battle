using System.Text;
using NUnit.Framework;
using Trial.Geometry;

namespace Trial.Geometry.Tests
{
    public class FrameSeriesTests
    {
        private static double[] Ramp(int n)
        {
            var v = new double[n];
            for (int i = 0; i < n; i++) v[i] = i + 1;
            return v;
        }

        [Test]
        public void PercentileIsNearestRank()
        {
            double[] v = Ramp(20);
            var scratch = new double[20];
            Assert.That(FrameMath.Percentile(v, 20, 95, scratch), Is.EqualTo(19));
            Assert.That(FrameMath.Percentile(v, 20, 99, scratch), Is.EqualTo(20));
            Assert.That(FrameMath.Percentile(v, 20, 50, scratch), Is.EqualTo(10));
            Assert.That(FrameMath.Percentile(v, 20, 100, scratch), Is.EqualTo(20));
            Assert.That(FrameMath.Percentile(v, 20, 1, scratch), Is.EqualTo(1));
            // 130 frames: rank ceil(123.5) = 124
            Assert.That(FrameMath.Percentile(Ramp(130), 130, 95, new double[130]), Is.EqualTo(124));
        }

        [Test]
        public void PercentileSortsACopyAndLeavesTheSeries()
        {
            double[] v = { 5, 1, 4, 2, 3 };
            Assert.That(FrameMath.Percentile(v, 5, 60, new double[5]), Is.EqualTo(3));
            Assert.That(v, Is.EqualTo(new double[] { 5, 1, 4, 2, 3 }));
        }

        [Test]
        public void OnlyTheFirstNValuesCount()
        {
            double[] v = { 1, 2, 3, 1000 };
            Assert.That(FrameMath.Mean(v, 3), Is.EqualTo(2));
            Assert.That(FrameMath.Max(v, 3), Is.EqualTo(3));
            Assert.That(FrameMath.CountAbove(v, 3, 2), Is.EqualTo(1));
            Assert.That(FrameMath.Percentile(v, 3, 99, new double[4]), Is.EqualTo(3));
        }

        [Test]
        public void NaNIsSkippedAndAllNaNIsNaN()
        {
            double[] v = { 10, double.NaN, 20 };
            Assert.That(FrameMath.Mean(v, 3), Is.EqualTo(15));
            Assert.That(FrameMath.Max(v, 3), Is.EqualTo(20));
            Assert.That(FrameMath.CountAbove(v, 3, 15), Is.EqualTo(1));
            Assert.That(FrameMath.Percentile(v, 3, 50, new double[3]), Is.EqualTo(10));
            double[] none = { double.NaN, double.NaN };
            Assert.That(FrameMath.Mean(none, 2), Is.NaN);
            Assert.That(FrameMath.Max(none, 2), Is.NaN);
            Assert.That(FrameMath.Percentile(none, 2, 95, new double[2]), Is.NaN);
            Assert.That(FrameMath.Mean(new double[0], 0), Is.NaN);
            Assert.That(FrameMath.Mean(new int[0], 0), Is.NaN);
        }

        [Test]
        public void CountAboveIsStrictlyAbove()
        {
            double[] v = { 33, 33.0001, 50, 12 };
            Assert.That(FrameMath.CountAbove(v, 4, FrameSeries.HitchMs), Is.EqualTo(2));
        }

        [Test]
        public void NumAndCsvFields()
        {
            Assert.That(FrameMath.Num(12.34567), Is.EqualTo("12.346"));
            Assert.That(FrameMath.Num(3), Is.EqualTo("3"));
            Assert.That(FrameMath.Num(double.NaN), Is.EqualTo("n/a"));
            Assert.That(FrameMath.Csv("explore-l1"), Is.EqualTo("explore-l1"));
            Assert.That(FrameMath.Csv("a,b"), Is.EqualTo("\"a,b\""));
            Assert.That(FrameMath.Csv("say \"hi\""), Is.EqualTo("\"say \"\"hi\"\"\""));
            Assert.That(FrameMath.FileSafe("探索 l1/idle"), Is.EqualTo("___l1_idle"));
            Assert.That(FrameMath.FileSafe(""), Is.EqualTo("run"));
        }

        [Test]
        public void AddStopsAtCapacityAndCountsTheRest()
        {
            var s = new FrameSeries(2, new string[0]);
            Assert.That(s.Add(), Is.EqualTo(0));
            Assert.That(s.Add(), Is.EqualTo(1));
            Assert.That(s.Full, Is.True);
            Assert.That(s.Add(), Is.EqualTo(-1));
            Assert.That(s.Count, Is.EqualTo(2));
            Assert.That(s.Dropped, Is.EqualTo(1));
            s.Clear();
            Assert.That((s.Count, s.Dropped), Is.EqualTo((0, 0)));
        }

        private static FrameSeries ThreeFrames()
        {
            var s = new FrameSeries(8, new[] { "Canvas.BuildBatch", "Missing.Marker" });
            double[] main = { 10, 40, 20 };
            for (int f = 0; f < 3; f++)
            {
                int i = s.Add();
                s.FrameMs[i] = 16.5;
                s.MainMs[i] = main[f];
                s.GcBytes[i] = f == 1 ? 2048 : 0;
                s.Batches[i] = 30;
                s.SetPass[i] = 6;
                s.MarkerMs[0][i] = f + 1;
                s.MarkerMs[1][i] = double.NaN;
                s.Repaints[0][i] = 3;   // box
                s.Repaints[1][i] = f;   // path
                s.Rebuilds[0][i] = f == 2 ? 6 : 0;
            }
            return s;
        }

        [Test]
        public void SummaryRowMatchesItsHeader()
        {
            FrameSeries s = ThreeFrames();
            string[] head = s.SummaryHeader().Split(',');
            string[] row = s.SummaryRow("explore-l1-idle", "2026-11-29 10:00:00", "1920x1080").Split(',');
            Assert.That(row.Length, Is.EqualTo(head.Length));
            string At(string column) => row[System.Array.IndexOf(head, column)];
            Assert.That(At("label"), Is.EqualTo("explore-l1-idle"));
            Assert.That(At("screen"), Is.EqualTo("1920x1080"));
            Assert.That(At("frames"), Is.EqualTo("3"));
            Assert.That(At("dropped"), Is.EqualTo("0"));
            Assert.That(At("main_ms_mean"), Is.EqualTo("23.333"));
            Assert.That(At("main_ms_p95"), Is.EqualTo("40"));
            Assert.That(At("main_ms_max"), Is.EqualTo("40"));
            Assert.That(At("main_over_33ms"), Is.EqualTo("1"));
            Assert.That(At("frame_over_33ms"), Is.EqualTo("0"));
            Assert.That(At("gc_kb_mean"), Is.EqualTo("0.667"));
            Assert.That(At("gc_kb_max"), Is.EqualTo("2"));
            Assert.That(At("batches_mean"), Is.EqualTo("30"));
            Assert.That(At("repaint_box_mean"), Is.EqualTo("3"));
            Assert.That(At("repaint_path_mean"), Is.EqualTo("1"));
            Assert.That(At("repaint_text_mean"), Is.EqualTo("0"));
            Assert.That(At("repaint_all_mean"), Is.EqualTo("4"));
            Assert.That(At("repaint_all_max"), Is.EqualTo("5"));
            Assert.That(At("rebuild_box_mean"), Is.EqualTo("2"));
            Assert.That(At("rebuild_all_max"), Is.EqualTo("6"));
            Assert.That(At("Canvas.BuildBatch_ms_mean"), Is.EqualTo("2"));
            Assert.That(At("Canvas.BuildBatch_ms_max"), Is.EqualTo("3"));
            // a marker this Editor does not have reads "n/a", not 0
            Assert.That(At("Missing.Marker_ms_mean"), Is.EqualTo("n/a"));
        }

        [Test]
        public void AMetricNeverReadIsNotAvailableInTheHitchCount()
        {
            var s = new FrameSeries(4, new string[0]);
            int i = s.Add();
            s.FrameMs[i] = 16;
            s.MainMs[i] = double.NaN;
            string[] head = s.SummaryHeader().Split(',');
            string[] row = s.SummaryRow("x", "t", "s").Split(',');
            Assert.That(row[System.Array.IndexOf(head, "main_over_33ms")], Is.EqualTo("n/a"));
            Assert.That(row[System.Array.IndexOf(head, "main_ms_mean")], Is.EqualTo("n/a"));
        }

        [Test]
        public void ALabelWithACommaStaysOneField()
        {
            FrameSeries s = ThreeFrames();
            string row = s.SummaryRow("map, layer 7", "t", "s");
            Assert.That(row, Does.StartWith("\"map, layer 7\",t,s,3,"));
        }

        [Test]
        public void FrameRowsMatchTheirHeader()
        {
            FrameSeries s = ThreeFrames();
            var sb = new StringBuilder();
            s.WriteFrames(sb);
            string[] lines = sb.ToString().TrimEnd('\n').Split('\n');
            Assert.That(lines.Length, Is.EqualTo(4));
            int columns = lines[0].Split(',').Length;
            Assert.That(lines[0], Does.StartWith("frame,frame_ms,main_ms,gc_bytes,batches,setpass,Canvas.BuildBatch_ms,Missing.Marker_ms,repaint_box,"));
            for (int l = 1; l < lines.Length; l++) Assert.That(lines[l].Split(',').Length, Is.EqualTo(columns));
            Assert.That(lines[2], Is.EqualTo("1,16.5,40,2048,30,6,2,n/a,3,1,0,0,0,0,0,0"));
        }

        [Test]
        public void DescribeNamesTheMainNumbers()
        {
            string d = ThreeFrames().Describe("battle-3-turns");
            Assert.That(d, Does.StartWith("battle-3-turns: 3 frames; main ms mean 23.333 p95 40 p99 40 max 40, over 33 ms 1"));
            Assert.That(d, Does.Contain("repaint/frame box 3 path 1 text 0 other 0"));
            Assert.That(d, Does.Contain("Canvas.BuildBatch ms mean 2"));
        }
    }
}
