namespace Watermelon
{
    public static class AnalyticsEvents
    {
        public const string FirstLaunch = "game_first_launch";
        public const string SessionStart = "game_session_start";
        public const string SessionEnd = "game_session_end";
        public const string PerformanceSnapshot = "perf_snapshot";
        public const string ErrorLogged = "error_logged";

        public const string CurrencySource = "currency_source";
        public const string CurrencySink = "currency_sink";

        public const string ParameterSessionNumber = "session_number";
    }
}
