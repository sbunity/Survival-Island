using UnityEngine;

namespace Watermelon
{
    public sealed class AnalyticsSDKBehavior : SDKBehavior
    {
        [SerializeField] AnalyticsSettings settings;

        private AnalyticsErrorReporter errorReporter;
        private AnalyticsPerformanceSampler performanceSampler;

        private bool isSessionTracked;

        public override void Init()
        {
            if (settings == null || !settings.IsEnabled)
                return;

            if (settings.TrackErrors)
            {
                errorReporter = new AnalyticsErrorReporter(settings.MaxErrorsPerSession);
                errorReporter.Enable();
            }

            if (settings.TrackPerformance)
                performanceSampler = new AnalyticsPerformanceSampler(settings.PerformanceInterval);

            isSessionTracked = true;

            AnalyticsSession.Begin(settings.SessionTimeout);
        }

        public override void OnUserConsentReceived()
        {
            Analytics.Initialise(settings, AnalyticsProviders.Create(settings));
        }

        private void Update()
        {
            performanceSampler?.Tick(Time.unscaledDeltaTime);
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (!isSessionTracked)
                return;

            if (isPaused)
            {
                AnalyticsSession.Pause();

                performanceSampler?.Reset();
            }
            else
            {
                AnalyticsSession.Resume();
            }
        }

        private void OnApplicationQuit()
        {
            if (isSessionTracked)
                AnalyticsSession.End();
        }

        private void OnDestroy()
        {
            errorReporter?.Disable();

            Analytics.Unload();
        }
    }
}
