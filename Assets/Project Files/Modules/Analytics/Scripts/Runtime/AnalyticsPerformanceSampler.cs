using UnityEngine;
using UnityEngine.Profiling;

namespace Watermelon
{
    internal sealed class AnalyticsPerformanceSampler
    {
        private const float WINDOW_DURATION = 1f;
        private const float BYTES_IN_MEGABYTE = 1024f * 1024f;

        private const string PARAMETER_FPS_AVERAGE = "fps_avg";
        private const string PARAMETER_FPS_MIN = "fps_min";
        private const string PARAMETER_MEMORY = "memory_mb";
        private const string PARAMETER_DEVICE_MEMORY = "device_memory_mb";
        private const string PARAMETER_QUALITY = "quality";

        private readonly float interval;

        private float elapsedTime;
        private int frames;

        private float windowTime;
        private int windowFrames;
        private float minimalFps;

        public AnalyticsPerformanceSampler(float interval)
        {
            this.interval = interval;

            Reset();
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            elapsedTime += deltaTime;
            frames++;

            windowTime += deltaTime;
            windowFrames++;

            if (windowTime >= WINDOW_DURATION)
            {
                minimalFps = Mathf.Min(minimalFps, windowFrames / windowTime);

                windowTime = 0f;
                windowFrames = 0;
            }

            if (elapsedTime >= interval)
                SendSnapshot();
        }

        public void Reset()
        {
            elapsedTime = 0f;
            frames = 0;

            windowTime = 0f;
            windowFrames = 0;
            minimalFps = float.MaxValue;
        }

        private void SendSnapshot()
        {
            var averageFps = frames / elapsedTime;

            Analytics.Event(AnalyticsEvents.PerformanceSnapshot)
                .Add(PARAMETER_FPS_AVERAGE, Mathf.RoundToInt(averageFps))
                .Add(PARAMETER_FPS_MIN, Mathf.RoundToInt(minimalFps < float.MaxValue ? minimalFps : averageFps))
                .Add(PARAMETER_MEMORY, Mathf.RoundToInt(Profiler.GetTotalAllocatedMemoryLong() / BYTES_IN_MEGABYTE))
                .Add(PARAMETER_DEVICE_MEMORY, SystemInfo.systemMemorySize)
                .Add(PARAMETER_QUALITY, QualitySettings.GetQualityLevel())
                .Send();

            Reset();
        }
    }
}
