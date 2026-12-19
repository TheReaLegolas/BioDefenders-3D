using System;
using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The one global event system (design doc, section 15, contract 4).
    /// Anything can publish an event; the HUD, the news ticker, the immune AI and the
    /// data logger all listen to the same events, so they never disagree about what happened.
    ///
    /// Usage:
    ///   EventBus.Subscribe&lt;RegionCaptured&gt;(OnRegionCaptured);
    ///   EventBus.Publish(new RegionCaptured { region = this });
    ///   EventBus.Unsubscribe&lt;RegionCaptured&gt;(OnRegionCaptured);   // in OnDisable/OnDestroy
    /// </summary>
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            handlers.TryGetValue(typeof(T), out var existing);
            handlers[typeof(T)] = Delegate.Combine(existing, handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (!handlers.TryGetValue(typeof(T), out var existing)) return;
            var left = Delegate.Remove(existing, handler);
            if (left == null) handlers.Remove(typeof(T));
            else handlers[typeof(T)] = left;
        }

        public static void Publish<T>(T evt)
        {
            if (!handlers.TryGetValue(typeof(T), out var d)) return;
            // Each listener runs on its own, so one broken listener can't stop the others.
            foreach (var single in d.GetInvocationList())
            {
                try { ((Action<T>)single)(evt); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>Forget every listener. Called when a match starts and when Play mode starts.</summary>
        public static void Clear() => handlers.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Clear();
    }
}
