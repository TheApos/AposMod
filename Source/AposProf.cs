using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

// Hitch logger: every Update / OnGUI of the mod is timed (AposProf.Start / Stop). When a frame took longer than
// 0.05 s, the log gets one line: how long the frame was, how much of it the mod took (by part) and whether the
// garbage collector ran. So "the game stutters" can be told apart: the mod's own time vs the game's.
// Log: %APPDATA%/7DaysToDie/logs/output_log_client__*.txt, lines "[AposMod] hitch".
public static class AposProf
{
    const float HitchSeconds = 0.05f;
    static readonly Dictionary<string, double> cur = new Dictionary<string, double>(), prev = new Dictionary<string, double>();
    static int frame = -1, gcLast = -1;
    static float lastLog = -100f;
    static readonly StringBuilder sb = new StringBuilder();
    // what the mod set off lately (ragdolls, effects, lights...): its cost can land in the engine's later work
    // (physics, rendering), outside the timed code, so the hitch line lists the events of the last 0.5 s
    static readonly List<KeyValuePair<float, string>> events = new List<KeyValuePair<float, string>>();

    public static void Note(string what)
    {
        events.Add(new KeyValuePair<float, string>(Time.realtimeSinceStartup, what));
        if (events.Count > 200) events.RemoveRange(0, 100);
    }

    public static long Start() { return Stopwatch.GetTimestamp(); }

    public static void Stop(string part, long t0)
    {
        double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
        Roll();
        double v;
        cur.TryGetValue(part, out v);
        cur[part] = v + ms;
    }

    // the first measurement of a new frame looks back at the frame that just ended
    static void Roll()
    {
        int f = Time.frameCount;
        if (f == frame) return;
        frame = f;
        int gc = System.GC.CollectionCount(0);
        float dt = Time.unscaledDeltaTime;          // the length of the frame that just ended
        if (gcLast >= 0 && dt > HitchSeconds && Time.realtimeSinceStartup - lastLog > 1f && cur.Count > 0)
        {
            lastLog = Time.realtimeSinceStartup;
            double total = 0;
            foreach (double v in cur.Values) total += v;
            sb.Length = 0;
            sb.Append("[AposMod] hitch ").Append(dt.ToString("0.00")).Append(" s: mod ").Append(total.ToString("0.0")).Append(" ms");
            foreach (KeyValuePair<string, double> kv in cur)
                if (kv.Value >= 0.5) sb.Append(", ").Append(kv.Key).Append(' ').Append(kv.Value.ToString("0.0"));
            sb.Append(gc > gcLast ? "; GC ran (" + (gc - gcLast) + ")" : "; no GC");
            if (cur.ContainsKey("AposMastery.Window")) sb.Append("; mastery window open");
            // the mod's events of the last 0.5 s before this frame ended, counted by kind
            Dictionary<string, int> recent = new Dictionary<string, int>();
            float now = Time.realtimeSinceStartup;
            foreach (KeyValuePair<float, string> e in events)
                if (now - e.Key <= 0.5f + dt) { int c; recent.TryGetValue(e.Value, out c); recent[e.Value] = c + 1; }
            if (recent.Count > 0)
            {
                sb.Append("; mod events:");
                foreach (KeyValuePair<string, int> kv in recent) sb.Append(' ').Append(kv.Key).Append(" x").Append(kv.Value);
            }
            else sb.Append("; no mod events");
            UnityEngine.Debug.Log(sb.ToString());
        }
        gcLast = gc;
        prev.Clear();
        cur.Clear();
    }
}
