using UnityEngine;
using AppsFlyerSDK;

namespace Watermelon
{
    public sealed class AppsFlyerSDKBehavior : SDKBehavior
    {
        [SerializeField] AppsFlyerSettings settings;

        public override async void OnUserConsentReceived()
        {
            if (settings == null || string.IsNullOrEmpty(settings.DevKey))
            {
                LogManager.LogError("[AppsFlyer]: Settings or DevKey is missing, skipping initialization.", LogCategory.Services);

                return;
            }

            if (settings.DebugMode)
                await AppsFlyer.enableDebug(true);

            // Reuses the IAB TCF string that UMPTaskBehavior already collected via Google's UMP,
            // instead of re-mapping GDPR consent manually through setConsentData.
            await AppsFlyer.enableTCFDataCollection(true);

            string appleAppId = string.IsNullOrEmpty(settings.IOSAppId) ? null : settings.IOSAppId;

            await AppsFlyer.init(settings.DevKey, appleAppId, this);
            await AppsFlyer.start();

            LogManager.Log("[AppsFlyer]: SDK started.", LogCategory.Services);
        }
    }
}
