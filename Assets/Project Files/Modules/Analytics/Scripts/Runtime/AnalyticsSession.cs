using System;
using UnityEngine;

namespace Watermelon
{
    public static class AnalyticsSession
    {
        private const string SESSION_NUMBER_KEY = "analytics_session_number";
        private const string FIRST_LAUNCH_KEY = "analytics_first_launch";
        private const string PENDING_DURATION_KEY = "analytics_pending_session_duration";

        private const string PARAMETER_DURATION = "duration_sec";
        private const string PARAMETER_INTERRUPTED = "interrupted";

        public static event Action Started;
        public static event Action<AnalyticsEvent> Ending;

        public static int Number { get; private set; }
        public static bool IsActive { get; private set; }
        public static float Duration => IsActive ? Mathf.Max(0f, CurrentTime - startTime) : 0f;

        private static float CurrentTime => isPaused ? pauseTime : Time.realtimeSinceStartup;

        private static float timeout;
        private static float startTime;
        private static float pauseTime;
        private static bool isPaused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Started = null;
            Ending = null;

            Number = 0;
            IsActive = false;

            isPaused = false;
        }

        internal static void Begin(float sessionTimeout)
        {
            if (IsActive)
                return;

            timeout = sessionTimeout;
            Number = PlayerPrefs.GetInt(SESSION_NUMBER_KEY, 0);

            ReportInterruptedSession();

            if (PlayerPrefs.GetInt(FIRST_LAUNCH_KEY, 0) == 0)
            {
                PlayerPrefs.SetInt(FIRST_LAUNCH_KEY, 1);

                Analytics.TrackEvent(AnalyticsEvents.FirstLaunch);
            }

            StartSession();
        }

        internal static void Pause()
        {
            if (!IsActive || isPaused)
                return;

            pauseTime = Time.realtimeSinceStartup;
            isPaused = true;

            PlayerPrefs.SetFloat(PENDING_DURATION_KEY, Duration);
            PlayerPrefs.Save();
        }

        internal static void Resume()
        {
            if (!isPaused)
                return;

            var pausedFor = Time.realtimeSinceStartup - pauseTime;

            if (pausedFor < timeout)
            {
                isPaused = false;

                ClearPendingSession();

                return;
            }

            FinishSession();
            StartSession();
        }

        internal static void End()
        {
            if (IsActive)
                FinishSession();
        }

        private static void StartSession()
        {
            isPaused = false;

            Number++;

            PlayerPrefs.SetInt(SESSION_NUMBER_KEY, Number);
            PlayerPrefs.Save();

            startTime = Time.realtimeSinceStartup;
            IsActive = true;

            Analytics.TrackEvent(AnalyticsEvents.SessionStart);

            Started?.Invoke();
        }

        private static void FinishSession()
        {
            var sessionEnd = Analytics.Event(AnalyticsEvents.SessionEnd)
                .Add(PARAMETER_DURATION, Mathf.RoundToInt(Duration));

            try
            {
                Ending?.Invoke(sessionEnd);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            IsActive = false;
            isPaused = false;

            ClearPendingSession();

            sessionEnd.Send();
        }

        private static void ReportInterruptedSession()
        {
            if (!PlayerPrefs.HasKey(PENDING_DURATION_KEY))
                return;

            var duration = PlayerPrefs.GetFloat(PENDING_DURATION_KEY, 0f);

            ClearPendingSession();

            Analytics.Event(AnalyticsEvents.SessionEnd)
                .Add(PARAMETER_DURATION, Mathf.RoundToInt(duration))
                .Add(PARAMETER_INTERRUPTED, true)
                .Send();
        }

        private static void ClearPendingSession()
        {
            if (!PlayerPrefs.HasKey(PENDING_DURATION_KEY))
                return;

            PlayerPrefs.DeleteKey(PENDING_DURATION_KEY);
            PlayerPrefs.Save();
        }
    }
}
