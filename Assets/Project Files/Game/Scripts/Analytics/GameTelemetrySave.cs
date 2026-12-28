using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    [System.Serializable]
    public class GameTelemetrySave : ISaveObject
    {
        [SerializeField] List<string> visitedWorlds = new List<string>();
        [SerializeField] List<string> finishedWorlds = new List<string>();

        public string LastWorld;
        public bool IsContentEndReached;

        public int BossAttempts;
        public int BossDeaths;
        public bool IsBossFightActive;

        public int TraderVisits;
        public int TraderVisitTrades;

        public bool MarkWorldVisited(string worldId)
        {
            return Add(ref visitedWorlds, worldId);
        }

        public bool MarkWorldFinished(string worldId)
        {
            return Add(ref finishedWorlds, worldId);
        }

        public void OnBeforeSave() { }

        private static bool Add(ref List<string> list, string value)
        {
            list ??= new List<string>();

            if (string.IsNullOrEmpty(value) || list.Contains(value))
                return false;

            list.Add(value);

            return true;
        }
    }
}
