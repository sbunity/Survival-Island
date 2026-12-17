namespace Watermelon
{
    public class AdImpressionData : IAnalyticsData
    {
        public string Platform { get; }
        public string Network { get; }
        public string Format { get; }
        public string AdUnit { get; }
        public string Placement { get; }
        public double Revenue { get; }
        public string Currency { get; }

        public AdImpressionData(string platform, string network, string format, string adUnit, string placement, double revenue, string currency)
        {
            Platform = platform;
            Network = network;
            Format = format;
            AdUnit = adUnit;
            Placement = placement;
            Revenue = revenue;
            Currency = currency;
        }
    }
}
