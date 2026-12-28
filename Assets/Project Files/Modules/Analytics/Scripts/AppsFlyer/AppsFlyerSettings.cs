using UnityEngine;

namespace Watermelon
{
    [CreateAssetMenu(fileName = "AppsFlyer Settings", menuName = "Data/Analytics/AppsFlyer Settings")]
    public class AppsFlyerSettings : ScriptableObject
    {
        [BoxGroup("AppsFlyer", "AppsFlyer")]
        [Tooltip("AppsFlyer Dev Key, required on all platforms. Available in the AppsFlyer dashboard.")]
        [SerializeField] string devKey;
        public string DevKey => devKey;

        [BoxGroup("AppsFlyer")]
        [Tooltip("Apple App Store numeric ID. Required for iOS, ignored on Android.")]
        [SerializeField] string iosAppId;
        public string IOSAppId => iosAppId;

        [BoxGroup("AppsFlyer")]
        [SerializeField] bool debugMode = false;
        public bool DebugMode => debugMode;
    }
}
