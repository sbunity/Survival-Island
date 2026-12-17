using UnityEngine;

namespace Watermelon
{
    public static partial class GameTelemetry
    {
        private static float worldLoadStartTime = -1f;

        public static void WorldLoadStarted()
        {
            worldLoadStartTime = Time.realtimeSinceStartup;
        }

        public static void WorldLoaded(WorldData world)
        {
#if MODULE_ANALYTICS
            if (world == null)
                return;

            var save = GetSave();
            var isFirstVisit = save.MarkWorldVisited(world.ID);

            save.LastWorld = GetWorldName(world);
            SaveController.MarkAsSaveIsRequired();

            var loadTime = worldLoadStartTime >= 0f ? Time.realtimeSinceStartup - worldLoadStartTime : 0f;
            worldLoadStartTime = -1f;

            Event(GameTelemetryEvents.WorldLoaded)
                .Add("load_sec", Mathf.Round(loadTime * 10f) / 10f)
                .Add("first_visit", isFirstVisit)
                .Send();

            RefreshUserProperties();
#endif
        }

        public static void WorldUnloading()
        {
#if MODULE_ANALYTICS
            food.Flush();
            economy.FlushIsland();
#endif
        }

        public static void WorldUnlocked(WorldData world)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.WorldUnlocked)
                .Add("unlocked_world", GetWorldName(world))
                .Send();
#endif
        }

        public static void TravelPopupOpened(bool isDepartureLocked)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.TravelPopupOpen)
                .Add("departure_locked", isDepartureLocked)
                .Send();
#endif
        }

        public static void WorldTravel(WorldData destination, int passengers)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.WorldTravel)
                .Add("from", GetWorldName(WorldController.CurrentWorld))
                .Add("to", GetWorldName(destination))
                .Add("helpers", passengers)
                .Send();
#endif
        }

        public static void HelperRelocated(HelperData helper, string destinationWorldId)
        {
#if MODULE_ANALYTICS
            if (helper == null)
                return;

            Event(GameTelemetryEvents.HelperRelocated)
                .Add("helper", string.IsNullOrEmpty(helper.DisplayName) ? helper.name : helper.DisplayName)
                .Add("to", GetWorldName(WorldController.GetWorldData(destinationWorldId)))
                .Send();
#endif
        }

        public static void SubworldEntered(SubworldBehavior subworld)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.SubworldEnter)
                .Add("subworld", GetObjectName(subworld))
                .Send();
#endif
        }

        public static void SubworldLeft(SubworldBehavior subworld, bool isForced)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.SubworldExit)
                .Add("subworld", GetObjectName(subworld))
                .Add("forced", isForced)
                .Send();
#endif
        }

        public static void IdleIncomeReceived(IdleProductionReport report)
        {
#if MODULE_ANALYTICS
            if (report == null || report.IsEmpty)
                return;

            Event(GameTelemetryEvents.IdleIncomeReceived)
                .Add("minutes", Mathf.RoundToInt(report.ElapsedMinutes))
                .Add("gathered", SumResources(report.Gathered))
                .Add("converted", SumResources(report.Converted))
                .Add("gathered_list", FormatResources(report.Gathered))
                .Send();
#endif
        }
    }
}
