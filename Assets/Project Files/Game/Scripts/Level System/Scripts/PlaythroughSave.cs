using UnityEngine;

namespace Watermelon
{
    public static class PlaythroughSave
    {
        public const string FILE_NAME = "progress";

        public static event SimpleCallback Restarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Restarted = null;
        }

        public static T Get<T>() where T : ISaveObject, new()
        {
            return SaveController.GetSaveObject<T>(FILE_NAME, null);
        }

        public static T Get<T>(string key) where T : ISaveObject, new()
        {
            return SaveController.GetSaveObject<T>(FILE_NAME, key);
        }

        public static void StartOver(WorldsDatabase worldsDatabase)
        {
            var worlds = worldsDatabase.Worlds;
            if (!worlds.IsNullOrEmpty())
            {
                foreach (WorldData worldData in worlds)
                {
                    if (worldData != null)
                        SaveController.DeleteFile(worldData.ID);
                }
            }

            SaveController.DeleteFile(FILE_NAME);

            Restarted?.Invoke();
        }
    }
}
