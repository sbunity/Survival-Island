using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public static partial class GameTelemetry
    {
        public const string QUIT_SOURCE_MENU = "menu";
        public const string QUIT_SOURCE_PAUSE = "pause";

        public const string SETTING_SOUND = "sound";
        public const string SETTING_MUSIC = "music";
        public const string SETTING_VIBRATION = "vibration";

        private const string FIRST_MOVE_KEY = "analytics_ftue_first_move";
        private const string FIRST_HARVEST_KEY = "analytics_ftue_first_harvest";
        private const string COMIC_SUFFIX = " comic";

        private static readonly HashSet<string> trackedOnceKeys = new HashSet<string>();

        private static bool isAppLoadedTracked;

        public static void AppLoaded()
        {
#if MODULE_ANALYTICS
            if (isAppLoadedTracked)
                return;

            isAppLoadedTracked = true;

            Event(GameTelemetryEvents.AppLoaded)
                .Add("load_sec", Mathf.Round(Time.realtimeSinceStartup * 10f) / 10f)
                .Send();
#endif
        }

        public static void MenuPlayClicked(bool opensIntro)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.MenuPlay)
                .Add("intro", opensIntro)
                .Send();
#endif
        }

        public static void NewGameStarted()
        {
#if MODULE_ANALYTICS
            var save = GetSave();

            Event(GameTelemetryEvents.NewGameStarted)
                .Add("prev_world", save != null ? save.LastWorld : string.Empty)
                .Add("prev_missions", MissionProgress.CompletedCount)
                .Send();
#endif
        }

        public static void GameQuit(string source)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.GameQuit)
                .Add("source", source)
                .Send();
#endif
        }

        public static void PlayerMoved()
        {
#if MODULE_ANALYTICS
            if (!TryMarkOnce(FIRST_MOVE_KEY))
                return;

            Event(GameTelemetryEvents.FirstMove)
                .Add("session_sec", Mathf.RoundToInt(AnalyticsSession.Duration))
                .Send();
#endif
        }

        public static void ComicStarted(Object comic)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.ComicStart)
                .Add("comic", GetComicId(comic))
                .Send();
#endif
        }

        public static void ComicFinished(Object comic, bool isSkipped, int pageIndex, int pagesCount)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.ComicEnd)
                .Add("comic", GetComicId(comic))
                .Add("skipped", isSkipped)
                .Add("page", Mathf.Clamp(pageIndex + 1, 0, pagesCount))
                .Add("pages", pagesCount)
                .Send();
#endif
        }

        public static void SettingChanged(string setting, bool isEnabled)
        {
#if MODULE_ANALYTICS
            Event(GameTelemetryEvents.SettingsChanged)
                .Add("setting", setting)
                .Add("enabled", isEnabled)
                .Send();
#endif
        }

        private static string GetComicId(Object comic)
        {
            var comicName = GetObjectName(comic).ToLowerInvariant();

            if (comicName.EndsWith(COMIC_SUFFIX))
                comicName = comicName.Substring(0, comicName.Length - COMIC_SUFFIX.Length);

            return comicName.Replace(' ', '_');
        }

        private static bool TryMarkOnce(string key)
        {
            if (!trackedOnceKeys.Add(key))
                return false;

            if (PlayerPrefs.GetInt(key, 0) != 0)
                return false;

            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();

            return true;
        }

#if MODULE_ANALYTICS
        private static void OnFirstResourceHit()
        {
            if (!TryMarkOnce(FIRST_HARVEST_KEY))
                return;

            Event(GameTelemetryEvents.FirstHarvest)
                .Add("session_sec", Mathf.RoundToInt(AnalyticsSession.Duration))
                .Send();
        }
#endif
    }
}
