using UnityEngine;

namespace Watermelon
{
    [CreateAssetMenu(fileName = "Analytics Settings", menuName = "Data/Core/Analytics Settings")]
    public sealed class AnalyticsSettings : ScriptableObject
    {
        [BoxGroup("Analytics", "Analytics")]
        [SerializeField] bool isEnabled = true;
        public bool IsEnabled => isEnabled;

        [BoxGroup("Analytics")]
        [SerializeField] bool logEvents = true;
        public bool LogEvents => logEvents;

        [BoxGroup("Session", "Session")]
        [SerializeField, Min(0f)] float sessionTimeout = 30f;
        public float SessionTimeout => sessionTimeout;

        [BoxGroup("Errors", "Errors")]
        [SerializeField] bool trackErrors = true;
        public bool TrackErrors => trackErrors;

        [BoxGroup("Errors")]
        [SerializeField, Min(1)] int maxErrorsPerSession = 10;
        public int MaxErrorsPerSession => maxErrorsPerSession;

        [BoxGroup("Performance", "Performance")]
        [SerializeField] bool trackPerformance = true;
        public bool TrackPerformance => trackPerformance;

        [BoxGroup("Performance")]
        [SerializeField, Min(10f)] float performanceInterval = 300f;
        public float PerformanceInterval => performanceInterval;
    }
}
