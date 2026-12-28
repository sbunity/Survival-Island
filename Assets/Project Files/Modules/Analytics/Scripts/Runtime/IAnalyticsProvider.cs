using System;

namespace Watermelon
{
    public interface IAnalyticsProvider
    {
        string Name { get; }

        void Initialise(AnalyticsSettings settings, Action<bool> onCompleted);

        void LogEvent(AnalyticsEvent analyticsEvent);

        void SetUserProperty(string name, string value);

        void SetUserId(string userId);
    }
}
