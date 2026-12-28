#if MODULE_ANALYTICS
using System.Collections.Generic;

namespace Watermelon
{
    public sealed class EconomyAnalyticsTracker
    {
        private const string SCOPE_ISLAND = "island";
        private const string SCOPE_SESSION = "session";

        private readonly Dictionary<CurrencyType, CurrencyFlow> islandFlows = new Dictionary<CurrencyType, CurrencyFlow>();
        private readonly Dictionary<CurrencyType, CurrencyFlow> sessionFlows = new Dictionary<CurrencyType, CurrencyFlow>();

        private bool isEnabled;

        public void Enable()
        {
            if (isEnabled || !CurrencyController.IsInitialized)
                return;

            isEnabled = true;

            CurrencyController.SubscribeGlobalCallback(OnCurrencyChanged);
        }

        public void Disable()
        {
            if (!isEnabled)
                return;

            isEnabled = false;

            CurrencyController.UnsubscribeGlobalCallback(OnCurrencyChanged);
        }

        public void FlushIsland()
        {
            Flush(islandFlows, SCOPE_ISLAND);
        }

        public void FlushSession()
        {
            Flush(sessionFlows, SCOPE_SESSION);
        }

        private void OnCurrencyChanged(Currency currency, int difference)
        {
            if (currency == null || difference == 0)
                return;

            Record(islandFlows, currency.CurrencyType, difference);
            Record(sessionFlows, currency.CurrencyType, difference);
        }

        private static void Record(Dictionary<CurrencyType, CurrencyFlow> flows, CurrencyType currencyType, int difference)
        {
            flows.TryGetValue(currencyType, out var flow);

            if (difference > 0)
                flow.Gained += difference;
            else
                flow.Spent -= difference;

            flows[currencyType] = flow;
        }

        private static void Flush(Dictionary<CurrencyType, CurrencyFlow> flows, string scope)
        {
            foreach (var pair in flows)
            {
                var currency = CurrencyController.IsInitialized ? CurrencyController.GetCurrency(pair.Key) : null;

                Analytics.Event(GameTelemetryEvents.EconomySummary)
                    .Add("scope", scope)
                    .Add("currency", pair.Key)
                    .Add("gained", pair.Value.Gained)
                    .Add("spent", pair.Value.Spent)
                    .Add("balance", currency != null ? currency.Amount : 0)
                    .Send();
            }

            flows.Clear();
        }

        private struct CurrencyFlow
        {
            public long Gained;
            public long Spent;
        }
    }
}
#endif
