using System;
using UnityEngine;

namespace MinigamePlatform.Core.GameStateMachine
{
    public class GameStateMachine
    {
        public IGameState CurrentState { get; private set; }

        public event Action<IGameState> OnStateChanged;

        public void ChangeState(IGameState newState)
        {
            if (newState == null)
            {
                Debug.LogWarning("[GameStateMachine] Attempted to change to a null state.");
                return;
            }

            if (CurrentState == newState)
            {
                return;
            }

            CurrentState?.Exit();
            CurrentState = newState;
            CurrentState.Enter();

            OnStateChanged?.Invoke(CurrentState);
        }

        public void Update()
        {
            CurrentState?.Update();
        }
    }
}
