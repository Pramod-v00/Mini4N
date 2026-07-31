using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Utilities
{
    public static class TaskExtensions
    {
        /// <summary>
        /// Safely runs a task fire-and-forget while logging any unhandled exceptions to the Unity console.
        /// </summary>
        public static void Forget(this Task task)
        {
            task.ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    Exception ex = t.Exception?.InnerException ?? t.Exception;
                    Debug.LogError($"[TaskExtensions] Exception in fire-and-forget task: {ex}");
                }
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
    }
}
