using UnityEngine;
using MinigamePlatform.Lobby;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using Utilities;

namespace MinigamePlatform.Core.GameStateMachine
{
    /// <summary>
    /// State entered when the match transitions to PREPARING (host starts match).
    /// Displays a loading/preparing overlay, handles seeker selection, and listens
    /// for state transition to LOADING_MAP.
    /// </summary>
    public class PreparingState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly LobbyService lobbyService;
        private readonly EventBus eventBus;

        public PreparingState(GameStateMachine stateMachine, LobbyService lobbyService, EventBus eventBus)
        {
            this.stateMachine = stateMachine;
            this.lobbyService = lobbyService;
            this.eventBus = eventBus;
        }

        public void Enter()
        {
            Debug.Log("[PreparingState] Entering match preparing state...");
            eventBus.Subscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
        }

        public void Exit()
        {
            Debug.Log("[PreparingState] Exiting match preparing state.");
            eventBus.Unsubscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
        }

        public void Update()
        {
        }

        private void HandleMatchStateChanged(MatchStateChangedEvent evt)
        {
            if (evt.State == MatchState.LOADING_MAP)
            {
                Debug.Log("[PreparingState] Match state changed to LOADING_MAP. Transitioning state...");
                // Next state transition will be triggered by state machine or bootstrapper
            }
        }
    }
}
