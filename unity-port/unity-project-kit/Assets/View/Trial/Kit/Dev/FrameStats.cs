// The Editor's frame meter (#789): frame by frame, the main thread's time, the garbage allocated, the batches and
// SetPass calls, the uGUI canvas markers, and how many kit graphics sent their vertices again or built their shape
// again (per kind: box, path, text glow / decoration, other). One measured stretch (a label: a screen or a moment)
// becomes one row of the summary CSV; its frames can go to a CSV of their own.
//
// Called from `uloop execute-dynamic-code` while playing, as many times as wanted without changing scenes:
//   Trial.Kit.FrameStats.Begin("explore-l1-idle");      later:  return Trial.Kit.FrameStats.End();
//   return Trial.Kit.FrameStats.Run("explore-l1-idle", 300);   // ends itself; the result is in Last and the Console
//   return Trial.Kit.FrameStats.Probe();                 // which of the metrics below this Editor has
//   return Trial.Kit.FrameStats.Markers("Canvas");       // the marker and counter names this Editor has
// Files go to <project>/Logs/FrameStats/: the Unity repo ignores Logs/, and it survives an Editor restart (Temp/
// does not). frame-summary.csv gets one row per stretch; frames-<time>-<label>.csv holds one row per frame.
//
// Editor only: everything but the two counting hooks is under UNITY_EDITOR, and the hooks are [Conditional], so a
// player build neither calls nor carries the meter. While nothing is measured there is no GameObject and a hook
// tests one bool. A measured frame allocates nothing: Begin allocates the recorders and the columns. The sums are
// Trial.Geometry's FrameSeries (engine-free, tested by dotnet).
//
// Reading: each recorder keeps every frame's sample (no wrap-around), and a frame takes the newest sample only when
// the count grew, so a marker that did not run in a frame reads 0 instead of an older frame's value. The driver runs
// first in Update, so the profiler's samples and the mesh counts it reads both belong to the frame before. The frame
// Begin is called in is partial and is dropped.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Trial.Geometry;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
#endif
using UnityEngine;

namespace Trial.Kit
{
    [AddComponentMenu("")]
#if UNITY_EDITOR
    [DefaultExecutionOrder(-32000)]
#endif
    public sealed class FrameStats : MonoBehaviour
    {
        // ---- the hooks (VectorGraphic calls them; stripped from a player build) ------------------------------------

        /// <summary>A graphic sends its vertices to uGUI again (OnPopulateMesh; a recolour included).</summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void CountRepaint(VectorGraphic g)
        {
#if UNITY_EDITOR
            if (_counting) Repaints[KindOf(g)]++;
#endif
        }

        /// <summary>A graphic builds its shape again (BuildMesh).</summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void CountRebuild(VectorGraphic g)
        {
#if UNITY_EDITOR
            if (_counting) Rebuilds[KindOf(g)]++;
#endif
        }

#if UNITY_EDITOR
        public const int DefaultMaxFrames = 3600;
        public const int MaxFramesLimit = 36000;

        /// <summary>The uGUI markers read every frame (time summed over the frame, all threads). A name this Editor does
        /// not have reads "n/a"; Markers("Canvas") lists the names it has. These four are the names Unity 6000.5.5f1 lists
        /// (probed in the Editor, 2026-11-29): it has no "Canvas.SendWillRenderCanvases" and no "CanvasUpdate.PreRender".</summary>
        internal static readonly string[] CanvasMarkers =
        {
            "Canvas.BuildBatch",
            "UIEvents.WillRenderCanvases",
            "UGUI.Rendering.UpdateBatches",
            "PostLateUpdate.PlayerUpdateCanvases",
        };

        // the four counters, in FrameSeries column order: main thread, garbage, batches, SetPass
        private static readonly string[] CounterNames = { "Main Thread", "GC Allocated In Frame", "Batches Count", "SetPass Calls Count" };
        private static readonly ProfilerCategory[] CounterCategories = { ProfilerCategory.Internal, ProfilerCategory.Memory, ProfilerCategory.Render, ProfilerCategory.Render };

        private const int MainR = 0, GcR = 1, BatchesR = 2, SetPassR = 3, FirstMarkerR = 4;

        private static readonly int[] Repaints = new int[FrameSeries.Kinds];
        private static readonly int[] Rebuilds = new int[FrameSeries.Kinds];
        private static bool _counting;

        private static FrameStats _driver;
        private static ProfilerRecorder[] _recorders;
        private static int[] _seen;
        private static FrameSeries _series;
        private static string _label;
        private static string _started;
        private static bool _warm;

        /// <summary>What the last finished stretch returned (also logged to the Console): Run's result is read here.</summary>
        public static string Last { get; private set; } = "";

        /// <summary>The folder the CSV files go to.</summary>
        public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/FrameStats"));

        public static bool Measuring => _series != null;

        // ---- the entry points ----------------------------------------------------------------------------------------

        /// <summary>
        /// Starts measuring a stretch named label. It ends with End(), or by itself after maxFrames frames. A stretch
        /// already running is ended and written first.
        /// </summary>
        public static string Begin(string label, int maxFrames = DefaultMaxFrames)
        {
            if (!Application.isPlaying) return "FrameStats: not playing (enter Play mode first)";
            if (maxFrames < 1 || maxFrames > MaxFramesLimit) return "FrameStats: maxFrames must be 1.." + MaxFramesLimit;
            string ended = Measuring ? Finish(true) + "\n" : "";

            _label = string.IsNullOrEmpty(label) ? "run" : label;
            _started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            _series = new FrameSeries(maxFrames, CanvasMarkers);
            int count = FirstMarkerR + CanvasMarkers.Length;
            _recorders = new ProfilerRecorder[count];
            _seen = new int[count];
            // a frame more than the series holds: the partial frame Begin is called in is read and dropped
            int capacity = maxFrames + 8;
            for (int r = 0; r < FirstMarkerR; r++)
                _recorders[r] = ProfilerRecorder.StartNew(CounterCategories[r], CounterNames[r], capacity, ProfilerRecorderOptions.SumAllSamplesInFrame);
            for (int m = 0; m < CanvasMarkers.Length; m++)
                _recorders[FirstMarkerR + m] = StartMarker(CanvasMarkers[m], capacity);
            Array.Clear(Repaints, 0, Repaints.Length);
            Array.Clear(Rebuilds, 0, Rebuilds.Length);
            _counting = true;
            _warm = true;

            if (!_driver)
            {
                // not DontSave: leaving Play mode must destroy it, so OnDestroy writes what was measured
                var go = new GameObject("FrameStats") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                _driver = go.AddComponent<FrameStats>();
            }
            return ended + "FrameStats: measuring '" + _label + "' (up to " + maxFrames + " frames); missing: " + MissingList();
        }

        /// <summary>Measures frames frames and ends by itself; the result goes to Last and the Console.</summary>
        public static string Run(string label, int frames)
        {
            string begun = Begin(label, frames);
            if (!Measuring) return begun;
            return begun + "\nFrameStats: ends by itself after " + frames + " frames; read FrameStats.Last or the Console";
        }

        /// <summary>Ends the stretch, appends its row to frame-summary.csv (and its frames to a CSV of their own when
        /// writeFrames) and returns the summary with the paths written.</summary>
        public static string End(bool writeFrames = true)
        {
            if (!Measuring) return "FrameStats: not measuring. Last: " + Last;
            return Finish(writeFrames);
        }

        /// <summary>The state: measuring (label, frames so far) or idle, and the last result.</summary>
        public static string Status()
        {
            if (!Measuring) return "FrameStats: idle. Last: " + Last;
            return "FrameStats: measuring '" + _label + "', " + _series.Count + " of " + _series.Capacity + " frames";
        }

        /// <summary>Whether each metric the meter reads is available in this Editor (its name is among the handles
        /// ProfilerRecorderHandle.GetAvailable lists, and a recorder on it is valid). Does not need Play mode.</summary>
        public static string Probe()
        {
            HashSet<string> available = AvailableNames();
            var sb = new StringBuilder("FrameStats probe (" + available.Count + " handles available):");
            for (int r = 0; r < FirstMarkerR; r++)
            {
                ProfilerRecorder rec = ProfilerRecorder.StartNew(CounterCategories[r], CounterNames[r], 1, ProfilerRecorderOptions.SumAllSamplesInFrame);
                Line(sb, CounterNames[r], available.Contains(CounterNames[r]), rec);
                rec.Dispose();
            }
            foreach (string name in CanvasMarkers)
            {
                ProfilerRecorder rec = StartMarker(name, 1);
                Line(sb, name, available.Contains(name), rec);
                rec.Dispose();
            }
            return sb.ToString();
        }

        /// <summary>The available marker and counter names that contain the text (case-insensitive; empty = all), one
        /// per line as "name | category | unit". Does not need Play mode.</summary>
        public static string Markers(string contains = "Canvas")
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var lines = new List<string>();
            foreach (ProfilerRecorderHandle h in handles)
            {
                ProfilerRecorderDescription d = ProfilerRecorderHandle.GetDescription(h);
                string name = d.Name;
                if (string.IsNullOrEmpty(name)) continue;
                if (!string.IsNullOrEmpty(contains) && name.IndexOf(contains, StringComparison.OrdinalIgnoreCase) < 0) continue;
                lines.Add(name + " | " + d.Category.Name + " | " + d.UnitType);
            }
            lines.Sort(StringComparer.Ordinal);
            return lines.Count + " of " + handles.Count + " handles contain '" + contains + "':\n" + string.Join("\n", lines);
        }

        // ---- recording -------------------------------------------------------------------------------------------------

        private void Update()
        {
            // A Begin during a measurement destroys the old driver, but Destroy waits for the frame's end: without this the
            // old driver would read one more row into the new series.
            if (_driver != this) return;
            if (!Measuring) return;
            if (_warm)
            {
                for (int r = 0; r < _recorders.Length; r++) _seen[r] = _recorders[r].Valid ? _recorders[r].Count : 0;
                Array.Clear(Repaints, 0, Repaints.Length);
                Array.Clear(Rebuilds, 0, Rebuilds.Length);
                _warm = false;
                return;
            }
            FrameSeries s = _series;
            int i = s.Add();
            if (i >= 0)
            {
                s.FrameMs[i] = Time.unscaledDeltaTime * 1000.0;
                s.MainMs[i] = Read(MainR, double.NaN);
                // a frame without a garbage sample allocated nothing
                s.GcBytes[i] = Read(GcR, 0);
                s.Batches[i] = Read(BatchesR, double.NaN);
                s.SetPass[i] = Read(SetPassR, double.NaN);
                for (int m = 0; m < s.MarkerMs.Length; m++) s.MarkerMs[m][i] = Read(FirstMarkerR + m, 0);
                for (int k = 0; k < FrameSeries.Kinds; k++)
                {
                    s.Repaints[k][i] = Repaints[k];
                    s.Rebuilds[k][i] = Rebuilds[k];
                }
            }
            Array.Clear(Repaints, 0, Repaints.Length);
            Array.Clear(Rebuilds, 0, Rebuilds.Length);
            if (s.Full) Finish(true);
        }

        // The newest sample when the recorder got one since the last frame, else none; NaN when the metric is missing.
        // Times come in ns and are returned in ms.
        private static double Read(int r, double none)
        {
            if (!_recorders[r].Valid) return double.NaN;
            int c = _recorders[r].Count;
            if (c <= _seen[r]) return none;
            _seen[r] = c;
            double v = _recorders[r].GetSample(c - 1).Value;
            return _recorders[r].UnitType == ProfilerMarkerDataUnit.TimeNanoseconds ? v / 1e6 : v;
        }

        private static string Finish(bool writeFrames)
        {
            FrameSeries s = _series;
            string label = _label;
            Stop();

            string summary;
            string framesPath = null;
            try
            {
                string folder = Folder;
                Directory.CreateDirectory(folder);
                string summaryPath = Path.Combine(folder, "frame-summary.csv");
                AppendSummary(summaryPath, s.SummaryHeader(), s.SummaryRow(label, _started, Screen.width + "x" + Screen.height));
                if (writeFrames && s.Count > 0)
                {
                    string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                    framesPath = Path.Combine(folder, "frames-" + stamp + "-" + FrameMath.FileSafe(label) + ".csv");
                    var sb = new StringBuilder();
                    s.WriteFrames(sb);
                    File.WriteAllText(framesPath, sb.ToString(), new UTF8Encoding(false));
                }
                summary = s.Describe(label) + "\nsummary: " + summaryPath + (framesPath != null ? "\nframes: " + framesPath : "");
            }
            catch (Exception e)
            {
                summary = s.Describe(label) + "\nFrameStats: could not write the CSV: " + e.Message;
            }
            Last = summary;
            Debug.Log("[FrameStats] " + summary);
            return summary;
        }

        // One row per stretch under one header; a file with another header (the columns changed) is kept aside.
        private static void AppendSummary(string path, string header, string row)
        {
            if (File.Exists(path))
            {
                string first;
                using (var reader = new StreamReader(path, Encoding.UTF8)) first = reader.ReadLine();
                if (first != header)
                {
                    string aside = Path.Combine(Path.GetDirectoryName(path), "frame-summary-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv");
                    File.Move(path, aside);
                }
            }
            var utf8 = new UTF8Encoding(false);
            if (!File.Exists(path)) File.WriteAllText(path, header + "\n", utf8);
            File.AppendAllText(path, row + "\n", utf8);
        }

        private static void Stop()
        {
            _counting = false;
            _series = null;
            if (_recorders != null)
                for (int r = 0; r < _recorders.Length; r++) _recorders[r].Dispose();
            _recorders = null;
            _seen = null;
            if (_driver)
            {
                Destroy(_driver.gameObject);
                _driver = null;
            }
        }

        // Leaving Play mode destroys the driver: what was measured so far is written.
        private void OnDestroy()
        {
            if (_driver != this) return;
            _driver = null;
            if (Measuring) Finish(true);
        }

        // ---- helpers -----------------------------------------------------------------------------------------------------

        private static int KindOf(VectorGraphic g)
        {
            if (g is BoxGraphic) return 0;
            if (g is PathGraphic) return 1;
            if (g is TextGlow || g is TextDecor) return 2;
            return 3;
        }

        // a marker is looked up by name alone: its category is not part of what we know about it
        private static ProfilerRecorder StartMarker(string name, int capacity)
        {
            var rec = new ProfilerRecorder(name, capacity, ProfilerRecorderOptions.SumAllSamplesInFrame);
            if (rec.Valid) rec.Start();
            return rec;
        }

        private static string MissingList()
        {
            var missing = new List<string>();
            for (int r = 0; r < _recorders.Length; r++)
                if (!_recorders[r].Valid) missing.Add(r < FirstMarkerR ? CounterNames[r] : CanvasMarkers[r - FirstMarkerR]);
            return missing.Count == 0 ? "none" : string.Join(", ", missing);
        }

        private static HashSet<string> AvailableNames()
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (ProfilerRecorderHandle h in handles)
            {
                string n = ProfilerRecorderHandle.GetDescription(h).Name;
                if (!string.IsNullOrEmpty(n)) names.Add(n);
            }
            return names;
        }

        private static void Line(StringBuilder sb, string name, bool listed, ProfilerRecorder rec)
        {
            sb.Append('\n').Append(name).Append(": ").Append(listed ? "listed" : "not listed");
            sb.Append(", recorder ").Append(rec.Valid ? "valid (" + rec.UnitType + ")" : "invalid");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (_recorders != null)
                for (int r = 0; r < _recorders.Length; r++) _recorders[r].Dispose();
            _recorders = null;
            _seen = null;
            _series = null;
            _driver = null;
            _counting = false;
            _warm = false;
            Array.Clear(Repaints, 0, Repaints.Length);
            Array.Clear(Rebuilds, 0, Rebuilds.Length);
        }
#endif
    }
}
