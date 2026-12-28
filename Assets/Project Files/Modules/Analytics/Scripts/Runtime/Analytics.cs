using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Watermelon
{
    public static class Analytics
    {
        private const int MAX_PENDING_EVENTS = 256;
        private const int MAX_NAME_LENGTH = 40;
        private const int MAX_PARAMETERS = 25;

        private static readonly Regex NamePattern = new Regex("^[A-Za-z][A-Za-z0-9_]*$");
        private static readonly string[] ReservedPrefixes = { "firebase_", "google_", "ga_" };
        private static readonly HashSet<string> ReservedEventNames = new HashSet<string>
        {
            "ad_activeview", "ad_click", "ad_exposure", "ad_query", "ad_reward", "adunit_exposure",
            "app_background", "app_clear_data", "app_exception", "app_remove", "app_store_refund",
            "app_store_subscription_cancel", "app_store_subscription_convert", "app_store_subscription_renew",
            "app_update", "app_upgrade", "dynamic_link_app_open", "dynamic_link_app_update", "dynamic_link_first_open",
            "error", "first_open", "first_visit", "in_app_purchase", "notification_dismiss", "notification_foreground",
            "notification_open", "notification_receive", "os_update", "session_start", "session_start_with_rollout",
            "user_engagement",
        };

        private static readonly List<IAnalyticsProvider> providers = new List<IAnalyticsProvider>();
        private static readonly List<IAnalyticsContext> contexts = new List<IAnalyticsContext>();
        private static readonly Dictionary<Type, Action<IAnalyticsData, AnalyticsEvent>> converters = new Dictionary<Type, Action<IAnalyticsData, AnalyticsEvent>>();
        private static readonly Queue<AnalyticsEvent> pendingEvents = new Queue<AnalyticsEvent>();
        private static readonly Dictionary<string, string> userProperties = new Dictionary<string, string>();
        private static readonly HashSet<string> validatedEvents = new HashSet<string>();

        private static string userId;
        private static int pendingInitialisations;
        private static bool isInitialising;

        public static bool IsReady { get; private set; }
        public static bool IsDispatching { get; private set; }
        public static bool HasProviders => providers.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            providers.Clear();
            contexts.Clear();
            converters.Clear();
            pendingEvents.Clear();
            userProperties.Clear();
            validatedEvents.Clear();

            userId = null;
            pendingInitialisations = 0;
            isInitialising = false;

            IsReady = false;
            IsDispatching = false;
        }

        public static void Initialise(AnalyticsSettings settings, IReadOnlyList<IAnalyticsProvider> candidates)
        {
            if (IsReady || isInitialising)
                return;

            isInitialising = true;

            if (settings == null || !settings.IsEnabled || candidates == null || candidates.Count == 0)
            {
                Complete();

                return;
            }

            pendingInitialisations = candidates.Count;

            for (var i = 0; i < candidates.Count; i++)
            {
                var provider = candidates[i];

                try
                {
                    provider.Initialise(settings, isSuccessful => OnProviderInitialised(provider, isSuccessful));
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);

                    OnProviderInitialised(provider, false);
                }
            }
        }

        public static void Unload()
        {
            providers.Clear();
            pendingEvents.Clear();

            pendingInitialisations = 0;
            isInitialising = false;

            IsReady = false;
        }

        public static AnalyticsEvent Event(string eventName)
        {
            return new AnalyticsEvent(eventName);
        }

        public static void TrackEvent(string eventName)
        {
            Event(eventName).Send();
        }

        public static void TrackEvent(string eventName, IAnalyticsData data)
        {
            var analyticsEvent = Event(eventName);

            if (data != null && converters.TryGetValue(data.GetType(), out var converter))
                converter(data, analyticsEvent);

            analyticsEvent.Send();
        }

        public static void RegisterConverter<T>(Action<T, AnalyticsEvent> converter) where T : IAnalyticsData
        {
            if (converter == null)
                return;

            converters[typeof(T)] = (data, analyticsEvent) => converter((T)data, analyticsEvent);
        }

        public static void AddContext(IAnalyticsContext context)
        {
            if (context != null && !contexts.Contains(context))
                contexts.Add(context);
        }

        public static void RemoveContext(IAnalyticsContext context)
        {
            contexts.Remove(context);
        }

        public static void SetUserProperty(string name, int value)
        {
            SetUserProperty(name, value.ToString(CultureInfo.InvariantCulture));
        }

        public static void SetUserProperty(string name, bool value)
        {
            SetUserProperty(name, value ? "true" : "false");
        }

        public static void SetUserProperty(string name, string value)
        {
            if (string.IsNullOrEmpty(name))
                return;

            value ??= string.Empty;

            if (userProperties.TryGetValue(name, out var currentValue) && currentValue == value)
                return;

            userProperties[name] = value;

            if (!IsReady)
                return;

            for (var i = 0; i < providers.Count; i++)
                SafeCall(providers[i], provider => provider.SetUserProperty(name, value));
        }

        public static void SetUserId(string id)
        {
            if (userId == id)
                return;

            userId = id;

            if (!IsReady)
                return;

            for (var i = 0; i < providers.Count; i++)
                SafeCall(providers[i], provider => provider.SetUserId(id));
        }

        internal static void Dispatch(AnalyticsEvent analyticsEvent)
        {
            if (analyticsEvent == null || string.IsNullOrEmpty(analyticsEvent.Name))
                return;

            if (IsReady && providers.Count == 0)
                return;

            AppendContext(analyticsEvent);
            Validate(analyticsEvent);

            if (!IsReady)
            {
                if (pendingEvents.Count >= MAX_PENDING_EVENTS)
                    pendingEvents.Dequeue();

                pendingEvents.Enqueue(analyticsEvent);

                return;
            }

            Deliver(analyticsEvent);
        }

        private static void OnProviderInitialised(IAnalyticsProvider provider, bool isSuccessful)
        {
            if (!isInitialising)
                return;

            if (isSuccessful)
                providers.Add(provider);
            else
                Debug.LogWarning($"[Analytics]: {provider.Name} provider failed to initialise.");

            pendingInitialisations--;

            if (pendingInitialisations <= 0)
                Complete();
        }

        private static void Complete()
        {
            isInitialising = false;
            IsReady = true;

            if (providers.Count == 0)
            {
                pendingEvents.Clear();

                return;
            }

            for (var i = 0; i < providers.Count; i++)
            {
                var provider = providers[i];

                if (!string.IsNullOrEmpty(userId))
                    SafeCall(provider, target => target.SetUserId(userId));

                foreach (var property in userProperties)
                    SafeCall(provider, target => target.SetUserProperty(property.Key, property.Value));
            }

            while (pendingEvents.Count > 0)
                Deliver(pendingEvents.Dequeue());
        }

        private static void Deliver(AnalyticsEvent analyticsEvent)
        {
            IsDispatching = true;

            try
            {
                for (var i = 0; i < providers.Count; i++)
                    SafeCall(providers[i], provider => provider.LogEvent(analyticsEvent));
            }
            finally
            {
                IsDispatching = false;
            }
        }

        private static void AppendContext(AnalyticsEvent analyticsEvent)
        {
            var contextParameters = new AnalyticsEvent(analyticsEvent.Name);

            if (AnalyticsSession.Number > 0)
                contextParameters.Add(AnalyticsEvents.ParameterSessionNumber, AnalyticsSession.Number);

            for (var i = 0; i < contexts.Count; i++)
            {
                try
                {
                    contexts[i].AppendParameters(contextParameters);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }

            var parameters = contextParameters.Parameters;

            for (var i = 0; i < parameters.Count; i++)
            {
                if (!analyticsEvent.Has(parameters[i].Name))
                    analyticsEvent.Add(parameters[i]);
            }
        }

        private static void SafeCall(IAnalyticsProvider provider, Action<IAnalyticsProvider> action)
        {
            try
            {
                action(provider);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void Validate(AnalyticsEvent analyticsEvent)
        {
            if (!validatedEvents.Add(analyticsEvent.Name))
                return;

            if (!IsValidName(analyticsEvent.Name) || ReservedEventNames.Contains(analyticsEvent.Name))
                Debug.LogWarning($"[Analytics]: event name '{analyticsEvent.Name}' is not accepted by Firebase.");

            if (analyticsEvent.Parameters.Count > MAX_PARAMETERS)
                Debug.LogWarning($"[Analytics]: event '{analyticsEvent.Name}' has {analyticsEvent.Parameters.Count} parameters, Firebase keeps only {MAX_PARAMETERS}.");

            for (var i = 0; i < analyticsEvent.Parameters.Count; i++)
            {
                var parameterName = analyticsEvent.Parameters[i].Name;

                if (!IsValidName(parameterName))
                    Debug.LogWarning($"[Analytics]: parameter '{parameterName}' of event '{analyticsEvent.Name}' is not accepted by Firebase.");
            }
        }

        private static bool IsValidName(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > MAX_NAME_LENGTH || !NamePattern.IsMatch(value))
                return false;

            for (var i = 0; i < ReservedPrefixes.Length; i++)
            {
                if (value.StartsWith(ReservedPrefixes[i], StringComparison.Ordinal))
                    return false;
            }

            return true;
        }
    }
}
