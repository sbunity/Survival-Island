using System.Collections.Generic;
using UnityEngine;
using Watermelon.IAPStore;

namespace Watermelon
{
    public static partial class GameTelemetry
    {
        public const string STORE_SOURCE_HUD = "hud";
        public const string STORE_SOURCE_SKINS = "skins";

        private static readonly HashSet<int> shownChestOffers = new HashSet<int>();
        private static readonly List<TimerRewardsHolder> storeTimers = new List<TimerRewardsHolder>();

        private static float minigameStartTime;

        public static void ChestOfferShown(ChestBehavior chest, ChestBehavior.UnlockType unlockType)
        {
#if MODULE_ANALYTICS
            if (chest == null || !shownChestOffers.Add(chest.GetInstanceID()))
                return;

            Event(GameTelemetryEvents.ChestOfferShown)
                .Add("unlock_type", unlockType)
                .Send();
#endif
        }

        public static void ChestOpened(ChestBehavior.UnlockType unlockType, bool isPlacedInWorld, Resource[] drop)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.ChestOpened)
                .Add("unlock_type", unlockType)
                .Add("origin", isPlacedInWorld ? "world" : "digging")
                .Add("reward", FormatResources(drop))
                .Send();
#endif
        }

        public static void DigSpotDug(bool isChestSpawned)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.DigSpotDug)
                .Add("chest", isChestSpawned)
                .Send();
#endif
        }

        public static void TraderRescued()
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.TraderRescued).Send();
#endif
        }

        public static void TraderArrived()
        {
#if MODULE_ANALYTICS
            var save = GetSave();

            save.TraderVisits++;
            save.TraderVisitTrades = 0;

            SaveController.MarkAsSaveIsRequired();

            Event(GameTelemetryEvents.TraderArrived)
                .Add("visit", save.TraderVisits)
                .Send();
#endif
        }

        public static void TraderWindowOpened(int availableOffers, bool hasMinigame)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.TraderWindowOpen)
                .Add("offers", availableOffers)
                .Add("has_minigame", hasMinigame)
                .Send();
#endif
        }

        public static void TraderTraded(TraderOffer offer)
        {
#if MODULE_ANALYTICS
            if (offer == null)
                return;

            GetSave().TraderVisitTrades++;
            SaveController.MarkAsSaveIsRequired();

            Event(GameTelemetryEvents.TraderTrade)
                .Add("give", FormatResources(offer.Give))
                .Add("receive", FormatResources(offer.Receive))
                .Send();
#endif
        }

        public static void TraderLeft(bool isLeavingEarly)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.TraderLeft)
                .Add("reason", isLeavingEarly ? "sold_out" : "timer")
                .Add("trades", GetSave().TraderVisitTrades)
                .Send();
#endif
        }

        public static void MinigameStarted(TraderMinigameDefinition definition, IMinigameStakeRule stakeRule, int seed)
        {
            minigameStartTime = Time.realtimeSinceStartup;

#if MODULE_ANALYTICS
            if (definition == null || stakeRule == null)
                return;

            Event(GameTelemetryEvents.MinigameStart)
                .Add("game", definition.Title)
                .Add("difficulty", definition.GetDifficultyTitle(seed))
                .Add("stake_type", stakeRule.Type)
                .Add("stake_currency", stakeRule.Stake.currency)
                .Add("stake", stakeRule.Stake.amount)
                .Add("prize", FormatResources(stakeRule.Prize))
                .Send();
#endif
        }

        public static void MinigameBlocked(TraderMinigameDefinition definition, string reason)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.MinigameBlocked)
                .Add("game", definition != null ? definition.Title : string.Empty)
                .Add("reason", reason)
                .Send();
#endif
        }

        public static void MinigameFinished(TraderMinigameDefinition definition, IMinigameStakeRule stakeRule, MinigameResult result)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.MinigameEnd)
                .Add("game", definition != null ? definition.Title : string.Empty)
                .Add("result", result.Outcome.ToString().ToLowerInvariant())
                .Add("score", (double)result.Score)
                .Add("duration_sec", Mathf.RoundToInt(Time.realtimeSinceStartup - minigameStartTime))
                .Add("prize", result.IsWin && stakeRule != null ? FormatResources(stakeRule.Prize) : string.Empty)
                .Send();
#endif
        }

        public static void SkinsPageOpened()
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.SkinsPageOpen).Send();
#endif
        }

        public static void StoreOpened(string source)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.StoreOpen)
                .Add("source", source)
                .Send();
#endif
        }

        static partial void ResetSessionState()
        {
            isInventoryFullTracked = false;
            navigationStallsReported = 0;

            shownChestOffers.Clear();
        }

#if MODULE_ANALYTICS
        private static void OnSkinUnlocked(ISkinData skin)
        {
            if (skin == null)
                return;

            Event(GameTelemetryEvents.SkinUnlocked)
                .Add("skin", skin.ID)
                .Send();
        }

        private static void OnSkinSelected(ISkinData skin)
        {
            if (skin == null)
                return;

            Event(GameTelemetryEvents.SkinSelected)
                .Add("skin", skin.ID)
                .Send();

            RefreshUserProperties();
        }

        private static void OnProductPurchased(ProductKeyType productKeyType)
        {
            RefreshUserProperties();
        }

        private static void SubscribeStoreTimers()
        {
            UnsubscribeStoreTimers();

            var store = UIController.GetPage<UIStore>();
            if (store == null)
                return;

            store.GetComponentsInChildren(true, storeTimers);

            foreach (var timer in storeTimers)
                timer.RewardReceived.AddListener(OnStoreTimerClaimed);
        }

        private static void UnsubscribeStoreTimers()
        {
            foreach (var timer in storeTimers)
            {
                if (timer != null)
                    timer.RewardReceived.RemoveListener(OnStoreTimerClaimed);
            }

            storeTimers.Clear();
        }

        private static void OnStoreTimerClaimed()
        {
            Event(GameTelemetryEvents.StoreTimerClaim).Send();
        }
#endif
    }
}
