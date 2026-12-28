using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public static class AnalyticsProviders
    {
        public static IReadOnlyList<IAnalyticsProvider> Create(AnalyticsSettings settings)
        {
            var providers = new List<IAnalyticsProvider>();

            if (settings == null || !settings.IsEnabled)
                return providers;

#if MODULE_FIREBASE_ANALYTICS
            providers.Add(new FirebaseAnalyticsProvider());
#endif

            if (settings.LogEvents && Debug.isDebugBuild)
                providers.Add(new DebugAnalyticsProvider());

            return providers;
        }
    }
}
