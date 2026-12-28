#if MODULE_FIREBASE_ANALYTICS
using System;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

namespace Watermelon
{
    [UnityEngine.Scripting.Preserve]
    public sealed class FirebaseAnalyticsProvider : IAnalyticsProvider
    {
        private const int MAX_STRING_LENGTH = 100;
        private const int MAX_USER_PROPERTY_LENGTH = 36;

        public string Name => "Firebase";

        public void Initialise(AnalyticsSettings settings, Action<bool> onCompleted)
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                var status = task.IsFaulted || task.IsCanceled ? DependencyStatus.UnavailableOther : task.Result;
                var isAvailable = status == DependencyStatus.Available;

                if (isAvailable)
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                else
                    Debug.LogError($"[Analytics]: Firebase dependencies are not available ({status}).");

                onCompleted?.Invoke(isAvailable);
            });
        }

        public void LogEvent(AnalyticsEvent analyticsEvent)
        {
            var source = analyticsEvent.Parameters;

            if (source.Count == 0)
            {
                FirebaseAnalytics.LogEvent(analyticsEvent.Name);

                return;
            }

            var parameters = new Parameter[source.Count];

            for (var i = 0; i < source.Count; i++)
                parameters[i] = Convert(source[i]);

            FirebaseAnalytics.LogEvent(analyticsEvent.Name, parameters);
        }

        public void SetUserProperty(string name, string value)
        {
            FirebaseAnalytics.SetUserProperty(name, Truncate(value, MAX_USER_PROPERTY_LENGTH));
        }

        public void SetUserId(string userId)
        {
            FirebaseAnalytics.SetUserId(userId);
        }

        private static Parameter Convert(AnalyticsParameter parameter)
        {
            switch (parameter.Type)
            {
                case AnalyticsParameterType.Long:
                    return new Parameter(parameter.Name, parameter.LongValue);

                case AnalyticsParameterType.Double:
                    return new Parameter(parameter.Name, parameter.DoubleValue);

                default:
                    return new Parameter(parameter.Name, Truncate(parameter.StringValue, MAX_STRING_LENGTH));
            }
        }

        private static string Truncate(string value, int length)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value.Length > length ? value.Substring(0, length) : value;
        }
    }
}
#endif
