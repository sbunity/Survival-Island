using System;
using System.Collections.Generic;
using System.Text;

namespace Watermelon
{
    public sealed class AnalyticsEvent
    {
        private readonly List<AnalyticsParameter> parameters = new List<AnalyticsParameter>();

        public string Name { get; }
        public IReadOnlyList<AnalyticsParameter> Parameters => parameters;

        internal AnalyticsEvent(string name)
        {
            Name = name;
        }

        public AnalyticsEvent Add(string name, string value)
        {
            return Add(new AnalyticsParameter(name, value));
        }

        public AnalyticsEvent Add(string name, int value)
        {
            return Add(new AnalyticsParameter(name, (long)value));
        }

        public AnalyticsEvent Add(string name, long value)
        {
            return Add(new AnalyticsParameter(name, value));
        }

        public AnalyticsEvent Add(string name, float value)
        {
            return Add(new AnalyticsParameter(name, (double)value));
        }

        public AnalyticsEvent Add(string name, double value)
        {
            return Add(new AnalyticsParameter(name, value));
        }

        public AnalyticsEvent Add(string name, bool value)
        {
            return Add(new AnalyticsParameter(name, value ? 1L : 0L));
        }

        public AnalyticsEvent Add(string name, Enum value)
        {
            return Add(new AnalyticsParameter(name, value != null ? value.ToString() : string.Empty));
        }

        public AnalyticsEvent Add(AnalyticsParameter parameter)
        {
            if (string.IsNullOrEmpty(parameter.Name))
                return this;

            var index = IndexOf(parameter.Name);
            if (index >= 0)
                parameters[index] = parameter;
            else
                parameters.Add(parameter);

            return this;
        }

        public bool Has(string name)
        {
            return IndexOf(name) >= 0;
        }

        public void Send()
        {
            Analytics.Dispatch(this);
        }

        public override string ToString()
        {
            if (parameters.Count == 0)
                return Name;

            var builder = new StringBuilder(Name);
            builder.Append(" (");

            for (var i = 0; i < parameters.Count; i++)
            {
                if (i > 0)
                    builder.Append(", ");

                builder.Append(parameters[i]);
            }

            builder.Append(')');

            return builder.ToString();
        }

        private int IndexOf(string name)
        {
            for (var i = 0; i < parameters.Count; i++)
            {
                if (parameters[i].Name == name)
                    return i;
            }

            return -1;
        }
    }
}
