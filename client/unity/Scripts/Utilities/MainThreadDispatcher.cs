using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utilities
{
    public class MainThreadDispatcher : MonoBehaviour
    {
        private static MainThreadDispatcher instance;
        private static readonly Queue<Action> actionQueue = new Queue<Action>();
        private static readonly List<Action> executionList = new List<Action>();
        private static readonly object queueLock = new object();
        private static readonly int mainThreadId;

        static MainThreadDispatcher()
        {
            mainThreadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
        }

        public static bool IsMainThread()
        {
            return System.Threading.Thread.CurrentThread.ManagedThreadId == mainThreadId;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad()
        {
            lock (queueLock)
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
            }
        }

        public static MainThreadDispatcher Instance
        {
            get
            {
                if (instance == null)
                {
                    if (!IsMainThread())
                    {
                        throw new InvalidOperationException("[MainThreadDispatcher] Instance accessed from background thread before initialization on main thread!");
                    }

                    lock (queueLock)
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
                    }
                }
                return instance;
            }
        }

        private void Awake()
        {
            lock (queueLock)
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
            executionList.Clear();
            lock (queueLock)
            {
                if (actionQueue.Count > 0)
                {
                    while (actionQueue.Count > 0)
                    {
                        executionList.Add(actionQueue.Dequeue());
                    }
                }
            }

            int count = executionList.Count;
            if (count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        executionList[i]?.Invoke();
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
