using System;
using System.Collections.Generic;

namespace Utilities
{
    public class EventBus
    {
        private readonly Dictionary<Type, List<object>> subscribers = new Dictionary<Type, List<object>>();
        private readonly object busLock = new object();

        public void Subscribe<T>(Action<T> action)
        {
            if (action == null) return;
            Type eventType = typeof(T);
            
            lock (busLock)
            {
                if (!subscribers.TryGetValue(eventType, out var list))
                {
                    list = new List<object>();
                    subscribers[eventType] = list;
                }
                list.Add(action);
            }
        }

        public void Unsubscribe<T>(Action<T> action)
        {
            if (action == null) return;
            Type eventType = typeof(T);

            lock (busLock)
            {
                if (subscribers.TryGetValue(eventType, out var list))
                {
                    list.Remove(action);
                    if (list.Count == 0)
                    {
                        subscribers.Remove(eventType);
                    }
                }
            }
        }

        public void Publish<T>(T eventData)
        {
            List<object> listCopy = null;
            Type eventType = typeof(T);

            lock (busLock)
            {
                if (subscribers.TryGetValue(eventType, out var list))
                {
                    listCopy = new List<object>(list);
                }
            }

            if (listCopy != null)
            {
                foreach (var subscriber in listCopy)
                {
                    try
                    {
                        ((Action<T>)subscriber)?.Invoke(eventData);
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError($"[EventBus] Error publishing event {eventType.Name}: {ex}");
                    }
                }
            }
        }
    }
}
