namespace Watermelon
{
    public static partial class GameTelemetry
    {
        public const string SOURCE_MISSION_REWARD = "mission_reward";
        public const string SOURCE_INVENTORY_SELL = "inventory_sell";
        public const string SOURCE_INVENTORY_SELL_ALL = "inventory_sell_all";
        public const string SOURCE_INVENTORY_SELL_AD = "inventory_sell_x3";
        public const string SINK_UPGRADE = "upgrade";
        public const string SINK_CHEST = "chest";

        public const string PLACEMENT_CHEST = "chest";
        public const string PLACEMENT_INVENTORY_SELL = "inventory_sell_x3";
        public const string PLACEMENT_UPGRADE = "upgrade";

        private static bool isInventoryFullTracked;

        public static void InventoryItemSold(CurrencyType currency, int amount, int coins)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.InventorySell)
                .Add("mode", "single")
                .Add("currency", currency)
                .Add("amount", amount)
                .Add("coins", coins)
                .Send();
#endif
        }

        public static void InventorySoldAll(int coins, bool isMultipliedByAd)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.InventorySell)
                .Add("mode", isMultipliedByAd ? "all_x3" : "all")
                .Add("coins", coins)
                .Send();
#endif
        }

        public static void InventoryFull(int capacity)
        {
#if MODULE_ANALYTICS
            if (isInventoryFullTracked)
                return;

            isInventoryFullTracked = true;

            Event(GameTelemetryEvents.InventoryFull)
                .Add("capacity", capacity)
                .Send();
#endif
        }

        public static void EnergyDepleted()
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.EnergyDepleted).Send();
#endif
        }

        public static void FoodConsumed(CurrencyType foodType, int restoredEnergy)
        {
#if MODULE_ANALYTICS
            food.Add(foodType, restoredEnergy);
#endif
        }
    }
}
