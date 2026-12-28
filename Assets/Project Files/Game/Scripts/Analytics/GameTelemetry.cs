using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Watermelon
{
    public static partial class GameTelemetry
    {
        private const string SAVE_KEY = "analytics";
        private const string MISSION_SAVE_KEY = "analytics_mission";
        private const int MAX_STRING_LENGTH = 100;

        private static bool isInGame;
        private static int sessionMissionsCompleted;

#if MODULE_ANALYTICS
        private static readonly GameTelemetryContext context = new GameTelemetryContext();
        private static readonly EconomyAnalyticsTracker economy = new EconomyAnalyticsTracker();
        private static readonly FoodAnalyticsBatch food = new FoodAnalyticsBatch();
#endif

        public static bool IsInGame => isInGame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            isInGame = false;
            isAppLoadedTracked = false;
            sessionMissionsCompleted = 0;
            playerDeaths = 0;
            buildingsDestroyed = 0;
            worldLoadStartTime = -1f;

            trackedOnceKeys.Clear();
            activeRaids.Clear();
            storeTimers.Clear();

            ResetSessionState();

#if MODULE_ANALYTICS
            GameTelemetryConverters.Register();

            Analytics.AddContext(context);

            AnalyticsSession.Started += OnSessionStarted;
            AnalyticsSession.Ending += OnSessionEnding;
#endif
        }

        public static void Initialise()
        {
#if MODULE_ANALYTICS
            if (isInGame)
                return;

            isInGame = true;

            economy.Enable();

            ResourceSourceBehavior.OnFirstTimeHit += OnFirstResourceHit;
            SkinController.SkinUnlocked += OnSkinUnlocked;
            SkinController.SkinSelected += OnSkinSelected;
            IAPManager.PurchaseCompleted += OnProductPurchased;

            SubscribeStoreTimers();

            RefreshUserProperties();
#endif
        }

        public static void Unload()
        {
#if MODULE_ANALYTICS
            if (!isInGame)
                return;

            isInGame = false;

            food.Flush();
            economy.Disable();

            ResourceSourceBehavior.OnFirstTimeHit -= OnFirstResourceHit;
            SkinController.SkinUnlocked -= OnSkinUnlocked;
            SkinController.SkinSelected -= OnSkinSelected;
            IAPManager.PurchaseCompleted -= OnProductPurchased;

            UnsubscribeStoreTimers();
#endif
        }

        public static void RefreshUserProperties()
        {
#if MODULE_ANALYTICS
            if (WorldController.CurrentWorld != null)
                Analytics.SetUserProperty(GameTelemetryUserProperties.CurrentWorld, WorldController.CurrentWorld.Scene.Name);

            Analytics.SetUserProperty(GameTelemetryUserProperties.MissionsCompleted, MissionProgress.CompletedCount);
            Analytics.SetUserProperty(GameTelemetryUserProperties.IsPayer, IAPManager.IsPayableUser());

#if MODULE_ADS
            Analytics.SetUserProperty(GameTelemetryUserProperties.NoAds, !AdsManager.IsForcedAdEnabled());
#endif

            if (SkinController.Instance != null)
            {
                var skin = SkinController.Instance.GetSelectedSkin<PlayerSkinsDatabase>();
                if (skin != null)
                    Analytics.SetUserProperty(GameTelemetryUserProperties.Skin, skin.ID);
            }

            var upgrades = GlobalUpgradesController.ActiveUpgrades;
            if (upgrades != null)
            {
                foreach (var upgrade in upgrades)
                {
                    if (upgrade != null && upgrade.GlobalUpgradeType != GlobalUpgradeType.None)
                        Analytics.SetUserProperty(GameTelemetryUserProperties.UpgradePrefix + upgrade.GlobalUpgradeType.ToString().ToLowerInvariant(), upgrade.UpgradeLevel);
                }
            }
#endif
        }

        private static GameTelemetrySave GetSave()
        {
            return PlaythroughSave.Get<GameTelemetrySave>(SAVE_KEY);
        }

        private static MissionAnalyticsSave GetMissionSave()
        {
            var world = WorldController.CurrentWorld;

            return world != null ? SaveController.GetSaveObject<MissionAnalyticsSave>(world.ID, MISSION_SAVE_KEY) : null;
        }

        private static string GetWorldName(WorldData world)
        {
            return world != null ? world.Scene.Name : string.Empty;
        }

        private static string GetObjectName(Object target)
        {
            if (target == null)
                return string.Empty;

            return target.name.Replace("(Clone)", string.Empty).Trim();
        }

        private static string FormatResources(IReadOnlyList<Resource> resources)
        {
            if (resources == null || resources.Count == 0)
                return string.Empty;

            var builder = new StringBuilder();

            for (var i = 0; i < resources.Count; i++)
            {
                if (builder.Length > 0)
                    builder.Append(',');

                builder.Append(resources[i].currency).Append(':').Append(resources[i].amount);
            }

            return builder.Length > MAX_STRING_LENGTH ? builder.ToString(0, MAX_STRING_LENGTH) : builder.ToString();
        }

        private static int SumResources(IReadOnlyList<Resource> resources)
        {
            if (resources == null)
                return 0;

            var total = 0;

            for (var i = 0; i < resources.Count; i++)
                total += resources[i].amount;

            return total;
        }

        static partial void ResetSessionState();

#if MODULE_ANALYTICS
        private static AnalyticsEvent Event(string eventName)
        {
            return Analytics.Event(eventName);
        }

        private static void OnSessionStarted()
        {
            sessionMissionsCompleted = 0;

            ResetSessionState();
        }

        private static void OnSessionEnding(AnalyticsEvent sessionEnd)
        {
            food.Flush();
            economy.FlushSession();

            sessionEnd.Add("missions_completed", sessionMissionsCompleted);
        }
#endif
    }
}
