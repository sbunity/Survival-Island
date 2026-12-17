namespace Watermelon
{
    [System.Serializable]
    public class MissionAnalyticsSave : ISaveObject
    {
        public string MissionId;
        public float StartGameTime;

        public void OnBeforeSave() { }
    }
}
