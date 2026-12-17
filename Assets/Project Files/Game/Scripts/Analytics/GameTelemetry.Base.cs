using Watermelon.GlobalUpgrades;

namespace Watermelon
{
    public static partial class GameTelemetry
    {
        private static int buildingsDestroyed;

        public static void TileUnlocked(ResourcesList cost)
        {
#if MODULE_ANALYTICS
            var analyticsEvent = Event(GameTelemetryEvents.TileUnlocked)
                .Add("price", SumResources(cost));

            if (cost != null && cost.Count > 0)
                analyticsEvent.Add("currency", cost[0].currency);

            analyticsEvent.Send();
#endif
        }

        public static void BuildingBuilt(BuildingBehavior building)
        {
#if MODULE_ANALYTICS
            AddBuilding(Event(GameTelemetryEvents.BuildingBuilt), building).Send();
#endif
        }

        public static void BuildingDestroyed(BuildingBehavior building)
        {
            buildingsDestroyed++;

#if MODULE_ANALYTICS
            AddBuilding(Event(GameTelemetryEvents.BuildingDestroyed), building).Send();
#endif
        }

        public static void BuildingRebuilt(BuildingBehavior building)
        {
#if MODULE_ANALYTICS
            AddBuilding(Event(GameTelemetryEvents.BuildingRebuilt), building).Send();
#endif
        }

        public static void ToolUnlocked(InteractionAnimationType tool)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.ToolUnlocked)
                .Add("tool", tool)
                .Send();
#endif
        }

        public static void ShipStageCompleted(ShipUpgradeStage stage)
        {
#if MODULE_ANALYTICS
            if (stage == null)
                return;

            Event(GameTelemetryEvents.ShipStageComplete)
                .Add("stage", string.IsNullOrEmpty(stage.Title) ? stage.ID : stage.Title)
                .Send();
#endif
        }

        public const string UPGRADES_SOURCE_MAIN = "main";
        public const string UPGRADES_SOURCE_BUILDING = "building";

        public static void UpgradesMenuOpened(string source, int upgradesCount)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.UpgradesMenuOpen)
                .Add("source", source)
                .Add("upgrades", upgradesCount)
                .Send();
#endif
        }

        public static void UpgradePurchased(IUpgrade upgrade, Resource price, bool isPaidWithAd)
        {
#if MODULE_ANALYTICS
            if (upgrade == null)
                return;

            var isGlobal = upgrade.Type == UpgradeType.Global;

            var analyticsEvent = Event(isGlobal ? GameTelemetryEvents.UpgradePurchased : GameTelemetryEvents.BuildingUpgraded)
                .Add("upgrade", upgrade is AbstactGlobalUpgrade globalUpgrade ? globalUpgrade.GlobalUpgradeType.ToString() : upgrade.Title)
                .Add("level", upgrade.UpgradeLevel)
                .Add("payment", isPaidWithAd ? "ad" : "currency");

            if (!isPaidWithAd)
            {
                analyticsEvent
                    .Add("price", price.amount)
                    .Add("currency", price.currency);
            }

            analyticsEvent.Send();

            if (isGlobal)
                RefreshUserProperties();
#endif
        }

#if MODULE_ANALYTICS
        private static AnalyticsEvent AddBuilding(AnalyticsEvent analyticsEvent, BuildingBehavior building)
        {
            if (building == null)
                return analyticsEvent;

            return analyticsEvent
                .Add("building", GetObjectName(building.gameObject))
                .Add("building_type", building.GetType().Name);
        }
#endif
    }
}
