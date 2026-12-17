namespace Watermelon
{
    public static class GameTelemetryEvents
    {
        public const string AppLoaded = "app_loaded";
        public const string MenuPlay = "menu_play";
        public const string NewGameStarted = "new_game_started";
        public const string GameQuit = "game_quit";

        public const string FirstMove = "ftue_first_move";
        public const string FirstHarvest = "ftue_first_harvest";
        public const string ComicStart = "comic_start";
        public const string ComicEnd = "comic_end";

        public const string MissionStart = "mission_start";
        public const string MissionComplete = "mission_complete";
        public const string MissionRewardClaim = "mission_reward_claim";
        public const string MissionPanelClick = "mission_panel_click";
        public const string IslandMissionsFinished = "island_missions_finished";
        public const string ContentEndReached = "content_end_reached";

        public const string WorldLoaded = "world_loaded";
        public const string WorldUnlocked = "world_unlocked";
        public const string TravelPopupOpen = "travel_popup_open";
        public const string WorldTravel = "world_travel";
        public const string SubworldEnter = "subworld_enter";
        public const string SubworldExit = "subworld_exit";
        public const string IdleIncomeReceived = "idle_income_received";

        public const string TileUnlocked = "tile_unlocked";
        public const string BuildingBuilt = "building_built";
        public const string BuildingUpgraded = "building_upgraded";
        public const string BuildingDestroyed = "building_destroyed";
        public const string BuildingRebuilt = "building_rebuilt";
        public const string ToolUnlocked = "tool_unlocked";
        public const string ShipStageComplete = "ship_stage_complete";

        public const string UpgradesMenuOpen = "upgrades_menu_open";
        public const string UpgradePurchased = "upgrade_purchased";

        public const string EconomySummary = "economy_summary";
        public const string InventorySell = "inventory_sell";
        public const string InventoryFull = "inventory_full";

        public const string EnergyDepleted = "energy_depleted";
        public const string FoodConsumed = "food_consumed";
        public const string PlayerDeath = "player_death";

        public const string RaidStart = "raid_start";
        public const string RaidEnd = "raid_end";
        public const string BaseUnderAttack = "base_under_attack";
        public const string BossFightStart = "boss_fight_start";
        public const string BossDefeated = "boss_defeated";

        public const string HelperRescued = "helper_rescued";
        public const string HelperRelocated = "helper_relocated";
        public const string HelperNavigationStalled = "helper_nav_stalled";

        public const string ChestOfferShown = "chest_offer_shown";
        public const string ChestOpened = "chest_opened";
        public const string DigSpotDug = "dig_spot_dug";

        public const string TraderRescued = "trader_rescued";
        public const string TraderArrived = "trader_arrived";
        public const string TraderWindowOpen = "trader_window_open";
        public const string TraderTrade = "trader_trade";
        public const string TraderLeft = "trader_left";

        public const string MinigameStart = "minigame_start";
        public const string MinigameEnd = "minigame_end";
        public const string MinigameBlocked = "minigame_blocked";

        public const string SkinsPageOpen = "skins_page_open";
        public const string SkinUnlocked = "skin_unlocked";
        public const string SkinSelected = "skin_selected";

        public const string StoreOpen = "store_open";
        public const string StoreTimerClaim = "store_timer_claim";

        public const string SettingsChanged = "settings_changed";
    }
}
