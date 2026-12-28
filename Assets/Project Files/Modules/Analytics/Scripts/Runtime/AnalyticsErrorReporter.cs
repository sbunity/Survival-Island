using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    internal sealed class AnalyticsErrorReporter
    {
        private const string PARAMETER_TYPE = "type";
        private const string PARAMETER_MESSAGE = "message";
        private const string PARAMETER_STACK = "stack";

        private readonly HashSet<string> reportedErrors = new HashSet<string>();
        private readonly int limit;

        private bool isEnabled;

        public AnalyticsErrorReporter(int limit)
        {
            this.limit = limit;
        }

        public void Enable()
        {
            if (isEnabled)
                return;

            isEnabled = true;

            Application.logMessageReceived += OnLogMessageReceived;
        }

        public void Disable()
        {
            if (!isEnabled)
                return;

            isEnabled = false;

            Application.logMessageReceived -= OnLogMessageReceived;
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception || Analytics.IsDispatching || reportedErrors.Count >= limit)
                return;

            var firstFrame = GetFirstLine(stackTrace);

            if (!reportedErrors.Add(condition + firstFrame))
                return;

            Analytics.Event(AnalyticsEvents.ErrorLogged)
                .Add(PARAMETER_TYPE, GetExceptionType(condition))
                .Add(PARAMETER_MESSAGE, condition)
                .Add(PARAMETER_STACK, firstFrame)
                .Send();
        }

        private static string GetExceptionType(string condition)
        {
            if (string.IsNullOrEmpty(condition))
                return string.Empty;

            var separatorIndex = condition.IndexOf(':');

            return separatorIndex > 0 ? condition.Substring(0, separatorIndex) : condition;
        }

        private static string GetFirstLine(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            var lineEnd = value.IndexOf('\n');

            return (lineEnd >= 0 ? value.Substring(0, lineEnd) : value).Trim();
        }
    }
}
