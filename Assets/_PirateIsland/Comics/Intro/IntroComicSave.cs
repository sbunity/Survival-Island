namespace Watermelon
{
    public static class IntroComicSave
    {
        private const string SAVE_KEY = "introComicWatched";

        public static bool IsWatched => GetSave().Value;

        public static void MarkWatched()
        {
            GetSave().Value = true;

            SaveController.MarkAsSaveIsRequired();
        }

        private static SimpleBoolSave GetSave()
        {
            return PlaythroughSave.Get<SimpleBoolSave>(SAVE_KEY);
        }
    }
}
