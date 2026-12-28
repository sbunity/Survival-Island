using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public static partial class GameTelemetry
    {
        private const int MAX_NAVIGATION_STALLS_PER_SESSION = 5;

        private static readonly Dictionary<RaidSpawner, RaidRecord> activeRaids = new Dictionary<RaidSpawner, RaidRecord>();

        private static int playerDeaths;
        private static int navigationStallsReported;

        public static void PlayerDied(DamageSource source, bool isDrowned)
        {
            playerDeaths++;

#if MODULE_ANALYTICS
            var save = GetSave();
            if (save.IsBossFightActive)
            {
                save.IsBossFightActive = false;
                save.BossDeaths++;

                SaveController.MarkAsSaveIsRequired();
            }

            var world = WorldController.WorldBehavior;
            var isInSubworld = world != null && world.SubworldHandler != null && world.SubworldHandler.IsSubworldActive;

            Event(GameTelemetryEvents.PlayerDeath)
                .Add("cause", isDrowned ? "drowned" : "enemy")
                .Add("killer", source != null && source.CharacterSource != null ? source.CharacterSource.GetType().Name : string.Empty)
                .Add("in_subworld", isInSubworld)
                .Send();
#endif
        }

        public static void RaidStarted(RaidSpawner spawner, EnemyType enemyType, int waveSize)
        {
            if (spawner == null)
                return;

            activeRaids[spawner] = new RaidRecord(Time.realtimeSinceStartup, playerDeaths, buildingsDestroyed);

#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.RaidStart)
                .Add("raid_type", enemyType)
                .Add("wave_size", waveSize)
                .Send();
#endif
        }

        public static void RaidCleared(RaidSpawner spawner, EnemyType enemyType)
        {
            if (spawner == null || !activeRaids.TryGetValue(spawner, out var record))
                return;

            activeRaids.Remove(spawner);

#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.RaidEnd)
                .Add("raid_type", enemyType)
                .Add("duration_sec", Mathf.RoundToInt(Time.realtimeSinceStartup - record.StartTime))
                .Add("buildings_destroyed", buildingsDestroyed - record.BuildingsDestroyed)
                .Add("player_died", playerDeaths > record.PlayerDeaths)
                .Send();
#endif
        }

        public static void RaidStopped(RaidSpawner spawner)
        {
            if (spawner != null)
                activeRaids.Remove(spawner);
        }

        public static void BaseUnderAttack()
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.BaseUnderAttack).Send();
#endif
        }

        public static void BossDamaged()
        {
#if MODULE_ANALYTICS
            var save = GetSave();
            if (save.IsBossFightActive)
                return;

            save.IsBossFightActive = true;
            save.BossAttempts++;

            SaveController.MarkAsSaveIsRequired();

            Event(GameTelemetryEvents.BossFightStart)
                .Add("attempt", save.BossAttempts)
                .Send();
#endif
        }

        public static void BossFightAbandoned()
        {
#if MODULE_ANALYTICS
            var save = GetSave();
            if (!save.IsBossFightActive)
                return;

            save.IsBossFightActive = false;
            SaveController.MarkAsSaveIsRequired();
#endif
        }

        public static void BossDefeated()
        {
#if MODULE_ANALYTICS
            var save = GetSave();

            save.IsBossFightActive = false;
            SaveController.MarkAsSaveIsRequired();

            Event(GameTelemetryEvents.BossDefeated)
                .Add("attempts", Mathf.Max(1, save.BossAttempts))
                .Add("deaths", save.BossDeaths)
                .Send();
#endif
        }

        public static void HelperRescued(HelperBehavior helper)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.HelperRescued)
                .Add("helper", GetHelperName(helper))
                .Send();
#endif
        }

        public static void HelperNavigationStalled(HelperBehavior helper, string state)
        {
#if MODULE_ANALYTICS
            if (navigationStallsReported >= MAX_NAVIGATION_STALLS_PER_SESSION)
                return;

            navigationStallsReported++;

            Event(GameTelemetryEvents.HelperNavigationStalled)
                .Add("helper", GetHelperName(helper))
                .Add("state", state)
                .Send();
#endif
        }

        private static string GetHelperName(HelperBehavior helper)
        {
            if (helper == null)
                return string.Empty;

            var data = helper.HelperData;

            return data != null && !string.IsNullOrEmpty(data.DisplayName) ? data.DisplayName : GetObjectName(helper.gameObject);
        }

        private readonly struct RaidRecord
        {
            public readonly float StartTime;
            public readonly int PlayerDeaths;
            public readonly int BuildingsDestroyed;

            public RaidRecord(float startTime, int playerDeaths, int buildingsDestroyed)
            {
                StartTime = startTime;
                PlayerDeaths = playerDeaths;
                BuildingsDestroyed = buildingsDestroyed;
            }
        }
    }
}
