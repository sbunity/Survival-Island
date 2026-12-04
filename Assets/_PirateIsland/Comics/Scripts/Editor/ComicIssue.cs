using UnityEngine;

namespace Watermelon
{
    public enum ComicIssueSeverity
    {
        Warning,
        Error
    }

    public readonly struct ComicIssue
    {
        public ComicIssueSeverity Severity { get; }
        public string Message { get; }
        public Object Context { get; }

        public bool IsError => Severity == ComicIssueSeverity.Error;

        public ComicIssue(ComicIssueSeverity severity, string message, Object context)
        {
            Severity = severity;
            Message = message;
            Context = context;
        }

        public void Log()
        {
            string text = $"[Comics]: {Message}";

            if (IsError)
            {
                Debug.LogError(text, Context);
            }
            else
            {
                Debug.LogWarning(text, Context);
            }
        }
    }
}
