namespace Watermelon
{
    public interface IAnalyticsContext
    {
        void AppendParameters(AnalyticsEvent analyticsEvent);
    }
}
