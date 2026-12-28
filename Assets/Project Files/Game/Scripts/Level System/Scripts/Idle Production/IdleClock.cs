namespace Watermelon
{
    public static class IdleClock
    {
        public static float Now
        {
            get
            {
                var timeSave = GetTimeSave();

                return timeSave != null ? timeSave.GameTime : 0f;
            }
        }

        public static TimeSave GetTimeSave()
        {
            return PlaythroughSave.Get<TimeSave>();
        }
    }
}
