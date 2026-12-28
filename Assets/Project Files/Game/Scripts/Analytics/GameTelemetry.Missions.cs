using UnityEngine;

namespace Watermelon
{
    public static partial class GameTelemetry
    {
        public static void MissionStageChanged(Mission mission, Mission.Stage previousStage, Mission.Stage stage)
        {
#if MODULE_ANALYTICS
            if (mission == null || previousStage == stage)
                return;

            if (stage == Mission.Stage.Active)
            {
                StoreMissionStart(mission);

                AddMission(Event(GameTelemetryEvents.MissionStart), mission).Send();
            }
            else if (stage == Mission.Stage.Finished)
            {
                AddMission(Event(GameTelemetryEvents.MissionComplete), mission)
                    .Add("duration_sec", GetMissionDuration(mission))
                    .Add("in_advance", previousStage == Mission.Stage.Uninitialised)
                    .Send();
            }
#endif
        }

        public static void MissionRewardClaimed(Mission mission, MissionClaimMethod method)
        {
#if MODULE_ANALYTICS
            if (mission == null)
                return;

            sessionMissionsCompleted++;

            var analyticsEvent = AddMission(Event(GameTelemetryEvents.MissionRewardClaim), mission)
                .Add("claim", method.ToString().ToLowerInvariant())
                .Add("reward_type", mission.RewardType);

            if (mission.RewardType == MissionRewardType.Resources && mission.ResourceReward != null)
            {
                analyticsEvent
                    .Add("reward", mission.ResourceReward.CurrencyType)
                    .Add("reward_amount", mission.ResourceReward.Amount);
            }
            else if (mission.RewardType == MissionRewardType.Tool && mission.ToolsReward != null)
            {
                analyticsEvent.Add("reward", mission.ToolsReward.InteractionToUnlock);
            }

            analyticsEvent.Send();

            RefreshUserProperties();
#endif
        }

        public static void MissionPanelClicked(Mission mission)
        {
#if MODULE_ANALYTICS
            if (mission == null)
                return;

            AddMission(Event(GameTelemetryEvents.MissionPanelClick), mission)
                .Add("stage", mission.MissionStage)
                .Send();
#endif
        }

        public static void IslandMissionsFinished(int missionsCount)
        {
#if MODULE_ANALYTICS
            var world = WorldController.CurrentWorld;
            if (world == null || !GetSave().MarkWorldFinished(world.ID))
                return;

            SaveController.MarkAsSaveIsRequired();

            Event(GameTelemetryEvents.IslandMissionsFinished)
                .Add("missions", missionsCount)
                .Send();
#endif
        }

        public static void ContentEndReached()
        {
#if MODULE_ANALYTICS
            var save = GetSave();
            if (save.IsContentEndReached)
                return;

            save.IsContentEndReached = true;
            SaveController.MarkAsSaveIsRequired();

            Event(GameTelemetryEvents.ContentEndReached)
                .Add("missions_completed", MissionProgress.CompletedCount)
                .Send();
#endif
        }

#if MODULE_ANALYTICS
        private static AnalyticsEvent AddMission(AnalyticsEvent analyticsEvent, Mission mission)
        {
            var title = string.IsNullOrEmpty(mission.Title) ? GetObjectName(mission.gameObject) : mission.Title;

            return analyticsEvent
                .Add("index", MissionsController.IndexOf(mission))
                .Add("mission_type", mission.GetType().Name)
                .Add("mission_name", title);
        }

        private static void StoreMissionStart(Mission mission)
        {
            var save = GetMissionSave();
            if (save == null || save.MissionId == mission.ID)
                return;

            save.MissionId = mission.ID;
            save.StartGameTime = IdleClock.Now;

            SaveController.MarkAsSaveIsRequired();
        }

        private static int GetMissionDuration(Mission mission)
        {
            var save = GetMissionSave();
            if (save == null || save.MissionId != mission.ID)
                return 0;

            return Mathf.RoundToInt(Mathf.Max(0f, IdleClock.Now - save.StartGameTime));
        }
#endif
    }
}
