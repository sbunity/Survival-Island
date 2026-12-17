#if MODULE_ANALYTICS
using UnityEngine;

namespace Watermelon
{
    public sealed class GameTelemetryContext : IAnalyticsContext
    {
        private const string PARAMETER_WORLD = "world";
        private const string PARAMETER_MISSION = "mission_index";
        private const string PARAMETER_PLAY_TIME = "play_time_min";

        public void AppendParameters(AnalyticsEvent analyticsEvent)
        {
            if (!GameTelemetry.IsInGame)
                return;

            var world = WorldController.CurrentWorld;
            if (world != null)
                analyticsEvent.Add(PARAMETER_WORLD, world.Scene.Name);

            var missionIndex = MissionsController.IndexOf(MissionsController.ActiveMission);
            if (missionIndex >= 0)
                analyticsEvent.Add(PARAMETER_MISSION, missionIndex);

            analyticsEvent.Add(PARAMETER_PLAY_TIME, Mathf.FloorToInt(IdleClock.Now / 60f));
        }
    }
}
#endif
