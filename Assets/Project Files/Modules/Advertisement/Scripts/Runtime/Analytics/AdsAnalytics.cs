namespace Watermelon
{
    public static class AdsAnalytics
    {
        public const string AdFreePeriodExpired = "ad_free_period_expired";
        public const string InterstitialDisplayed = "ad_interstitial_shown";
        public const string RVClicked = "ad_rewarded_click";
        public const string RVResult = "ad_rewarded_result";
        public const string AdImpression = "ad_impression";

        public const string ResultRewarded = "rewarded";
        public const string ResultFailed = "failed";
        public const string ResultNotAvailable = "not_available";

        [System.Serializable]
        public class AnalyticsIntData : IAnalyticsData
        {
            public string InterstitialSource { get; }

            public AnalyticsIntData(string interstitialSource)
            {
                InterstitialSource = interstitialSource;
            }
        }

        [System.Serializable]
        public class AnalyticsRVData : IAnalyticsData
        {
            public string RVSource { get; }

            public AnalyticsRVData(string rvSource)
            {
                RVSource = rvSource;
            }
        }

        [System.Serializable]
        public class AnalyticsRVResultData : IAnalyticsData
        {
            public string RVSource { get; }
            public string Result { get; }

            public AnalyticsRVResultData(string rvSource, string result)
            {
                RVSource = rvSource;
                Result = result;
            }
        }
    }
}
