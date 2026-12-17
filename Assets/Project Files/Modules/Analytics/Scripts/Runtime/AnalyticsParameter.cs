using System.Globalization;

namespace Watermelon
{
    public readonly struct AnalyticsParameter
    {
        public string Name { get; }
        public AnalyticsParameterType Type { get; }

        public string StringValue { get; }
        public long LongValue { get; }
        public double DoubleValue { get; }

        public AnalyticsParameter(string name, string value)
        {
            Name = name;
            Type = AnalyticsParameterType.String;
            StringValue = value ?? string.Empty;
            LongValue = 0;
            DoubleValue = 0;
        }

        public AnalyticsParameter(string name, long value)
        {
            Name = name;
            Type = AnalyticsParameterType.Long;
            StringValue = null;
            LongValue = value;
            DoubleValue = 0;
        }

        public AnalyticsParameter(string name, double value)
        {
            Name = name;
            Type = AnalyticsParameterType.Double;
            StringValue = null;
            LongValue = 0;
            DoubleValue = value;
        }

        public string FormatValue()
        {
            switch (Type)
            {
                case AnalyticsParameterType.Long:
                    return LongValue.ToString(CultureInfo.InvariantCulture);

                case AnalyticsParameterType.Double:
                    return DoubleValue.ToString("0.###", CultureInfo.InvariantCulture);

                default:
                    return StringValue;
            }
        }

        public override string ToString()
        {
            return $"{Name}={FormatValue()}";
        }
    }
}
