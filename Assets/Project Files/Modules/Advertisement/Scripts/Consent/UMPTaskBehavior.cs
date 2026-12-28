using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if MODULE_ADMOB
using GoogleMobileAds.Ump.Api;
#endif

namespace Watermelon
{
    public sealed class UMPTaskBehavior : MonoBehaviour, ISDKTaskBehavior, IConsentProvider
    {
        private const float UPDATE_TIMEOUT = 10.0f;

        /// <summary>
        /// UMP allows ad requests. It's also true when the user declined consent, so don't treat it as granted consent.
        /// </summary>
        public bool CanRequestAds { get; private set; }

        [SerializeField] bool isUMPEnabled = true;
        public bool IsUMPEnabled => isUMPEnabled;

        [ShowIf("isUMPEnabled")]
        [Tooltip("Set TagForUnderAgeOfConsent (TFUA) to indicate whether a user is under the age of consent. Consent is not requested from the user when TFUA is set to true. Mixed audience apps should set this parameter for child users to ensure consent is not requested.")]
        [SerializeField] bool umpTagForUnderAgeOfConsent = false;
        public bool UMPTagForUnderAgeOfConsent => umpTagForUnderAgeOfConsent;

        [Space]
        [ShowIf("isUMPEnabled")]
        [SerializeField] bool umpDebugMode = false;
        public bool UMPDebugMode => umpDebugMode;

        [ShowIf("isUMPEnabled")]
        [SerializeField] DebugGeography umpDebugGeography;
        public DebugGeography UMPDebugGeography => umpDebugGeography;

        [ShowIf("isUMPEnabled")]
        [SerializeField] List<string> testDevices;
        public List<string> TestDevices => testDevices;

        private SDKInitializer initializer;

        private LoadingTask task;
        public LoadingTask Task => task;

        public void Init(SDKInitializer initializer)
        {
            this.initializer = initializer;

            task = new UMPLoadingTask(initializer, this);
        }

        public sealed class UMPLoadingTask : LoadingTask
        {
            private SDKInitializer initializer;
            private UMPTaskBehavior behavior;

            private volatile bool isUpdateReceived;

            public UMPLoadingTask(SDKInitializer initializer, UMPTaskBehavior behavior) : base()
            {
                this.initializer = initializer;
                this.behavior = behavior;
            }

            public override void OnTaskActivated()
            {
                if(!behavior.isUMPEnabled)
                {
                    LogManager.Log("[Loading]: UMP is disabled, skipping task.", LogCategory.Services);

                    CompleteTask(CompleteStatus.Skipped);

                    return;
                }

#if MODULE_ADMOB
                if (ConsentInformation.CanRequestAds())
                {
                    LogManager.Log("[Loading]: UMP is already completed, ad can be loaded.", LogCategory.Services);

                    behavior.CanRequestAds = true;

                    CompleteTask(CompleteStatus.Completed);

                    return;
                }

                ConsentRequestParameters requestParameters = GetRequestParameters();

                behavior.StartCoroutine(UpdateTimeoutCoroutine());

                ConsentInformation.Update(requestParameters, (FormError updateError) =>
                {
                    // Timeout has already been reached and the game continued without waiting for UMP
                    if (IsFinished) return;

                    // UMP callbacks aren't guaranteed to run on the main thread, so don't use Unity API (e.g. StopCoroutine) here
                    isUpdateReceived = true;

                    if (updateError != null)
                    {
                        Debug.LogError("[Loading]: Failed to gather consent: " + updateError.Message);

                        CompleteTask(CompleteStatus.Failed);

                        return;
                    }

                    ConsentForm.LoadAndShowConsentFormIfRequired((FormError showError) =>
                    {
                        if (showError != null)
                        {
                            Debug.LogError("[Loading]: Failed to show consent: " + showError.Message);

                            CompleteTask(CompleteStatus.Failed);

                            return;
                        }

                        if (ConsentInformation.CanRequestAds())
                        {
                            LogManager.Log("[Loading]: UMP successfully completed.", LogCategory.Services);

                            behavior.CanRequestAds = true;

                            CompleteTask(CompleteStatus.Completed);
                        }
                        else
                        {
                            Debug.LogWarning("[Loading]: UMP is finished, but consent wasn't obtained.");

                            CompleteTask(CompleteStatus.Failed);
                        }
                    });

#if UNITY_EDITOR
                    // Workaround for AdMob UMP canvas sorting order
                    GameObject canvasObject = GameObject.Find("ConsentForm(Clone)");
                    if (canvasObject != null)
                    {
                        Canvas canvas = canvasObject.GetComponent<Canvas>();
                        if (canvas != null)
                        {
                            canvas.sortingOrder = 9999;
                        }
                    }
#endif
                });
#else
                LogManager.Log("[Loading]: UMP SDK is missing, skipping task.", LogCategory.Services);

                CompleteTask(CompleteStatus.Skipped);
#endif
            }

#if MODULE_ADMOB
            private IEnumerator UpdateTimeoutCoroutine()
            {
                yield return new WaitForSecondsRealtime(UPDATE_TIMEOUT);

                // After the update is received the consent form can be opened for as long as the player needs
                if (!isUpdateReceived && !IsFinished)
                {
                    Debug.LogError("[Loading]: UMP didn't respond in time, continue without consent.");

                    CompleteTask(CompleteStatus.Failed);
                }
            }

            private ConsentRequestParameters GetRequestParameters()
            {
                ConsentRequestParameters requestParameters = new ConsentRequestParameters();

                if (behavior.UMPDebugMode)
                {
                    requestParameters.ConsentDebugSettings = new ConsentDebugSettings()
                    {
                        DebugGeography = (GoogleMobileAds.Ump.Api.DebugGeography)behavior.UMPDebugGeography,
                        TestDeviceHashedIds = behavior.TestDevices
                    };
                }

                return requestParameters;
            }
#endif
        }

        public enum DebugGeography
        {
            Disabled = 0,
            EEA = 1,
            NotEEA = 2
        }
    }
}
