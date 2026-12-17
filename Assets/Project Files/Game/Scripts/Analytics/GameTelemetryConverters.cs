#if MODULE_ANALYTICS
using System.Text;

namespace Watermelon
{
    public static class GameTelemetryConverters
    {
        private const int MAX_STRING_LENGTH = 100;

        public static void Register()
        {
            Analytics.RegisterConverter<AnalyticsCurrencyData>(ConvertCurrency);
            Analytics.RegisterConverter<AnalyticsIAPData>(ConvertPurchase);
            Analytics.RegisterConverter<AnalyticsIAPFailData>(ConvertPurchaseFail);

#if MODULE_ADS
            Analytics.RegisterConverter<AdsAnalytics.AnalyticsRVData>((data, analyticsEvent) => analyticsEvent.Add("placement", data.RVSource));
            Analytics.RegisterConverter<AdsAnalytics.AnalyticsIntData>((data, analyticsEvent) => analyticsEvent.Add("placement", data.InterstitialSource));
            Analytics.RegisterConverter<AdsAnalytics.AnalyticsRVResultData>((data, analyticsEvent) => analyticsEvent.Add("placement", data.RVSource).Add("result", data.Result));
            Analytics.RegisterConverter<AdImpressionData>(ConvertImpression);
#endif
        }

        private static void ConvertCurrency(AnalyticsCurrencyData data, AnalyticsEvent analyticsEvent)
        {
            analyticsEvent.Add("source", data.Source);

            if (data.CurrenciesDelta == null || data.CurrenciesDelta.Count == 0)
                return;

            var builder = new StringBuilder();

            foreach (var pair in data.CurrenciesDelta)
            {
                if (builder.Length == 0)
                {
                    analyticsEvent.Add("currency", pair.Key);
                    analyticsEvent.Add("amount", pair.Value);
                }
                else
                {
                    builder.Append(',');
                }

                builder.Append(pair.Key).Append(':').Append(pair.Value);
            }

            if (data.CurrenciesDelta.Count > 1)
                analyticsEvent.Add("currencies", Truncate(builder.ToString()));
        }

        private static void ConvertPurchase(AnalyticsIAPData data, AnalyticsEvent analyticsEvent)
        {
            AddProduct(data.Item, analyticsEvent);

            if (string.IsNullOrEmpty(data.IsoCurrencyCode))
                return;

            analyticsEvent
                .Add("price", (double)data.LocalizedPrice)
                .Add("currency", data.IsoCurrencyCode)
                .Add("is_first", data.IsFirstPurchase);
        }

        private static void ConvertPurchaseFail(AnalyticsIAPFailData data, AnalyticsEvent analyticsEvent)
        {
            AddProduct(data.Item, analyticsEvent);

            analyticsEvent.Add("reason", data.FailureReason);
        }

        private static void AddProduct(IAPItem item, AnalyticsEvent analyticsEvent)
        {
            if (item == null)
                return;

            analyticsEvent
                .Add("product", item.ProductKeyType)
                .Add("product_id", item.ID);
        }

#if MODULE_ADS
        private static void ConvertImpression(AdImpressionData data, AnalyticsEvent analyticsEvent)
        {
            analyticsEvent
                .Add("ad_platform", data.Platform)
                .Add("ad_source", data.Network)
                .Add("ad_format", data.Format)
                .Add("ad_unit_name", data.AdUnit)
                .Add("placement", data.Placement)
                .Add("currency", data.Currency)
                .Add("value", data.Revenue);
        }
#endif

        private static string Truncate(string value)
        {
            return value.Length > MAX_STRING_LENGTH ? value.Substring(0, MAX_STRING_LENGTH) : value;
        }
    }
}
#endif
