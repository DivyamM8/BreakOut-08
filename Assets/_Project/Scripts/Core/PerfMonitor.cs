using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// Debug-only frame-time report (Editor and development builds). Every few seconds it writes one "[Perf]" line to
    /// the log: average and worst frame, CPU main thread, GPU, and how the game's own work splits into scripts,
    /// animation, physics and rendering (the editor's own time is listed separately). Frames slower than the spike
    /// limit are reported on their own line with the same breakdown, at most once a second. Starts by itself; nothing to
    /// place in the scene. F6 switches it on and off.
    /// </summary>
    public class PerfMonitor : MonoBehaviour
    {
        private const float ReportInterval = 3f;
        private const float SpikeLimitMs = 33f;

        private struct Marker
        {
            public string Label;
            public ProfilerRecorder Recorder;
        }

        private Marker[] markers;
        private ProfilerRecorder mainThread;
        private readonly FrameTiming[] timings = new FrameTiming[1];
        private float windowStart;
        private int frames;
        private double sumMs;
        private double worstMs;
        private double sumGpuMs;
        private int gpuFrames;
        private double[] sums;
        private float lastSpikeLog = -10f;
        private bool on = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (!Debug.isDebugBuild)
                return;
#if UNITY_EDITOR
            UnityEditor.PlayerSettings.enableFrameTimingStats = true;
#endif
            var host = new GameObject("PerfMonitor") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<PerfMonitor>();
        }

        private void OnEnable()
        {
            mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            markers = new[]
            {
                Make("scripts", ProfilerCategory.Scripts, "Update.ScriptRunBehaviourUpdate"),
                Make("late", ProfilerCategory.Scripts, "PreLateUpdate.ScriptRunBehaviourLateUpdate"),
                Make("anim", ProfilerCategory.Animation, "PreLateUpdate.DirectorUpdateAnimationBegin"),
                Make("animEnd", ProfilerCategory.Animation, "PreLateUpdate.DirectorUpdateAnimationEnd"),
                Make("physics", ProfilerCategory.Physics, "FixedUpdate.PhysicsFixedUpdate"),
                Make("nav", ProfilerCategory.Ai, "PreLateUpdate.AIUpdatePostScript"),
                Make("render", ProfilerCategory.Render, "PostLateUpdate.FinishFrameRendering"),
                Make("particles", ProfilerCategory.Particles, "PreLateUpdate.ParticleSystemBeginUpdateAll"),
                Make("gc", ProfilerCategory.Memory, "GC.Collect"),
                Make("editor", ProfilerCategory.Internal, "EditorLoop"),
            };
            sums = new double[markers.Length];
            ResetWindow();
        }

        private void OnDisable()
        {
            mainThread.Dispose();
            foreach (Marker marker in markers)
                marker.Recorder.Dispose();
        }

        private static Marker Make(string label, ProfilerCategory category, string name)
        {
            return new Marker { Label = label, Recorder = ProfilerRecorder.StartNew(category, name, 1) };
        }

        private void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f6Key.wasPressedThisFrame)
            {
                on = !on;
                Debug.Log($"[Perf] Monitor {(on ? "on" : "off")}.");
                ResetWindow();
            }
            if (!on)
                return;

            // Values of the previous frame (recorders report a frame once it is complete).
            double frameMs = mainThread.Valid && mainThread.LastValue > 0 ? mainThread.LastValue * 1e-6 : Time.unscaledDeltaTime * 1000.0;
            frames++;
            sumMs += frameMs;
            if (frameMs > worstMs)
                worstMs = frameMs;
            for (int i = 0; i < markers.Length; i++)
                sums[i] += Ms(markers[i]);

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0)
            {
                sumGpuMs += timings[0].gpuFrameTime;
                gpuFrames++;
            }

            if (frameMs > SpikeLimitMs && Time.unscaledTime - lastSpikeLog > 1f && Time.unscaledTime > 3f)
            {
                lastSpikeLog = Time.unscaledTime;
                var spike = new StringBuilder($"[Perf] Spike {frameMs:0.0} ms:");
                foreach (Marker marker in markers)
                    spike.Append($" {marker.Label} {Ms(marker):0.0}");
                spike.Append($" | character meshes drawn {VisibleCharacters()}");
                Debug.Log(spike.ToString());
            }

            if (Time.unscaledTime - windowStart < ReportInterval || frames == 0)
                return;
            double average = sumMs / frames;
            var line = new StringBuilder($"[Perf] {1000.0 / average:0} FPS avg ({average:0.0} ms), worst {worstMs:0.0} ms");
            line.Append(gpuFrames > 0 ? $", GPU {sumGpuMs / gpuFrames:0.0} ms |" : ", GPU n/a |");
            for (int i = 0; i < markers.Length; i++)
                line.Append(markers[i].Recorder.Valid ? $" {markers[i].Label} {sums[i] / frames:0.0}" : $" {markers[i].Label} n/a");
            line.Append($" | character meshes drawn {VisibleCharacters()} | lights {VisibleLights()} | at {Where()}");
            Debug.Log(line.ToString());
            ResetWindow();
        }

        private static double Ms(Marker marker)
        {
            return marker.Recorder.Valid ? marker.Recorder.LastValue * 1e-6 : 0.0;
        }

        private void ResetWindow()
        {
            windowStart = Time.unscaledTime;
            frames = gpuFrames = 0;
            sumMs = worstMs = sumGpuMs = 0.0;
            if (sums != null)
                System.Array.Clear(sums, 0, sums.Length);
        }

        private static int VisibleCharacters()
        {
            int count = 0;
            foreach (SkinnedMeshRenderer skin in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (skin.isVisible && skin.GetComponentInParent<Animator>() != null && skin.GetComponentInParent<Camera>() == null)
                    count++;
            }
            return count;
        }

        private static int VisibleLights()
        {
            int count = 0;
            foreach (Light light in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.enabled && light.type != LightType.Directional)
                    count++;
            }
            return count;
        }

        private static string Where()
        {
            Camera view = Camera.main;
            if (view == null)
                return "?";
            Vector3 p = view.transform.position;
            return $"({p.x:0}, {p.y:0}, {p.z:0})";
        }
    }
}
