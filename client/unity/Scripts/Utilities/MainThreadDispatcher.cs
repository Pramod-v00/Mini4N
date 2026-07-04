using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utilities
{
    public class MainThreadDispatcher : MonoBehaviour
    {
        private static MainThreadDispatcher instance;
        private static readonly Queue<Action> actionQueue = new Queue<Action>();
        private static readonly object queueLock = new object();

        public static MainThreadDispatcher Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<MainThreadDispatcher>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("MainThreadDispatcher");
                        instance = go.AddComponent<MainThreadDispatcher>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        public void Enqueue(Action action)
        {
            if (action == null) return;
            
            lock (queueLock)
            {
                actionQueue.Enqueue(action);
            }
        }

        private void Update()
        {
            List<Action> localQueue = null;

            lock (queueLock)
            {
                if (actionQueue.Count > 0)
                {
                    localQueue = new List<Action>(actionQueue);
                    actionQueue.Clear();
                }
            }

            if (localQueue != null)
            {
                foreach (var action in localQueue)
                {
                    try
                    {
                        action?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[MainThreadDispatcher] Error executing action: {ex}");
                    }
                }
            }
        }

        public static void RunOnMainThread(Action action)
        {
            Instance.Enqueue(action);
        }
    }
}
