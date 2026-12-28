using System;
using UnityEngine;

namespace Watermelon
{
    public sealed class DebugAnalyticsProvider : IAnalyticsProvider
    {
        public string Name => "Debug";

        public void Initialise(AnalyticsSettings settings, Action<bool> onCompleted)
        {
            onCompleted?.Invoke(true);
        }

        public void LogEvent(AnalyticsEvent analyticsEvent)
        {
            Debug.Log($"[Analytics]: {analyticsEvent}");
        }

        public void SetUserProperty(string name, string value)
        {
            Debug.Log($"[Analytics]: user property {name}={value}");
        }

        public void SetUserId(string userId)
        {
            Debug.Log($"[Analytics]: user id {userId}");
        }
    }
}
