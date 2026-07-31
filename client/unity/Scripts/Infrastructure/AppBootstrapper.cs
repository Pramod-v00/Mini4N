using System;
using UnityEngine;
using Utilities;
using MinigamePlatform.Authentication;
using MinigamePlatform.Lobby;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Networking;
using MinigamePlatform.Networking.Contracts;
using MinigamePlatform.Infrastructure.Storage;
using MinigamePlatform.Core.GameStateMachine;
using MinigamePlatform.Core.SceneLoading;
using MinigamePlatform.UI.RoomBrowser;
using MinigamePlatform.UI.LobbyRoom;
using MinigamePlatform.UI.Chat;
using MinigamePlatform.UI.SeekerSelection;
using MinigamePlatform.UI.RoleAnnouncement;
using MinigamePlatform.Gameplay.Services;
using MinigamePlatform.Gameplay.UI;

namespace MinigamePlatform.Infrastructure
{
    /// <summary>
    /// Lightweight Composition Root and Bootstrapper for the Mini4N Unity client.
    /// Initializes core services, networking, event routing, presenters, and GameStateMachine.
    /// Easily replaceable by VContainer, Zenject, or another DI framework in future milestones.
    /// </summary>
    public class AppBootstrapper : MonoBehaviour
    {
        [Header("Backend Configuration")]
        [SerializeField] private string apiBaseUrl = "http://localhost:8080";
        [SerializeField] private string wsUrl = "ws://localhost:8080/ws-game";

        [Header("UI Views")]
        [SerializeField] private RoomBrowserView roomBrowserView;
        [SerializeField] private LobbyRoomView lobbyRoomView;
        [SerializeField] private ChatView chatView;
        [SerializeField] private SeekerSelectionView seekerSelectionView;
        [SerializeField] private RoleAnnouncementView roleAnnouncementView;
        [SerializeField] private GameplayView gameplayView;

        // Core Infrastructure Services
        public EventBus EventBus { get; private set; }
        public ITokenStorage TokenStorage { get; private set; }
        public ApiClient ApiClient { get; private set; }
        public IWebSocketConnection WebSocketConnection { get; private set; }
        public StompClient StompClient { get; private set; }
        public AuthService AuthService { get; private set; }
        public LobbyService LobbyService { get; private set; }
        public ChatService ChatService { get; private set; }
        public GameplayService GameplayService { get; private set; }
        public MapSceneResolver MapSceneResolver { get; private set; }
        public SceneLoader SceneLoader { get; private set; }

        // State Machine & Presenters
        public GameStateMachine StateMachine { get; private set; }
        public RoomBrowserPresenter RoomBrowserPresenter { get; private set; }
        public LobbyRoomPresenter LobbyRoomPresenter { get; private set; }
        public ChatPresenter ChatPresenter { get; private set; }
        public SeekerSelectionPresenter SeekerSelectionPresenter { get; private set; }
        public RoleAnnouncementPresenter RoleAnnouncementPresenter { get; private set; }
        public GameplayPresenter GameplayPresenter { get; private set; }

        // Cached States
        private LobbyBrowserState lobbyBrowserState;
        private LobbyRoomState lobbyRoomState;
        private PreparingState preparingState;
        private SelectingSeekerState selectingSeekerState;
        private LoadingMapState loadingMapState;
        private RoleAnnouncementState roleAnnouncementState;
        private SeekingState seekingState;
        private FinishedState finishedState;

        private void Awake()
        {
            // 1. Initialize MainThreadDispatcher
            MainThreadDispatcher.Initialize();

            // 2. Instantiate Core Infrastructure
            EventBus = new EventBus();
            TokenStorage = new PlayerPrefsTokenStorage();
            ApiClient = new ApiClient(apiBaseUrl);
            WebSocketConnection = new NativeWebSocketConnection();
            StompClient = new StompClient(WebSocketConnection, EventBus);
            AuthService = new AuthService(apiBaseUrl, TokenStorage, EventBus);
            LobbyService = new LobbyService(apiBaseUrl, StompClient, AuthService, EventBus);
            ChatService = new ChatService(StompClient, AuthService, EventBus);
            GameplayService = new GameplayService(StompClient, ApiClient, AuthService, LobbyService, EventBus);
            MapSceneResolver = new MapSceneResolver();
            SceneLoader = new SceneLoader(MapSceneResolver, LobbyService);

            // 3. Initialize State Machine
            StateMachine = new GameStateMachine();

            // 4. Construct Presenters
            RoomBrowserPresenter = new RoomBrowserPresenter(
                roomBrowserView,
                LobbyService,
                AuthService,
                EventBus,
                StateMachine,
                () => lobbyRoomState
            );

            LobbyRoomPresenter = new LobbyRoomPresenter(
                lobbyRoomView,
                LobbyService,
                AuthService,
                StompClient,
                EventBus,
                StateMachine,
                () => lobbyBrowserState
            );

            ChatPresenter = new ChatPresenter(
                chatView,
                ChatService,
                AuthService,
                EventBus
            );

            SeekerSelectionPresenter = new SeekerSelectionPresenter(
                seekerSelectionView,
                LobbyService,
                AuthService,
                EventBus
            );

            RoleAnnouncementPresenter = new RoleAnnouncementPresenter(
                roleAnnouncementView,
                LobbyService,
                AuthService,
                EventBus
            );

            GameplayPresenter = new GameplayPresenter(
                gameplayView,
                GameplayService,
                LobbyService,
                AuthService,
                EventBus,
                StateMachine,
                () => lobbyRoomState
            );

            // 5. Construct Game States
            lobbyBrowserState = new LobbyBrowserState(StateMachine, RoomBrowserPresenter, roomBrowserView);
            lobbyRoomState = new LobbyRoomState(StateMachine, LobbyRoomPresenter, lobbyRoomView, ChatPresenter, chatView);
            preparingState = new PreparingState(StateMachine, LobbyService, EventBus);
            selectingSeekerState = new SelectingSeekerState(StateMachine, SeekerSelectionPresenter, seekerSelectionView);
            loadingMapState = new LoadingMapState(StateMachine, LobbyService, EventBus, SceneLoader);
            roleAnnouncementState = new RoleAnnouncementState(StateMachine, RoleAnnouncementPresenter, roleAnnouncementView);
            seekingState = new SeekingState(StateMachine, GameplayService, GameplayPresenter, gameplayView);
            finishedState = new FinishedState(StateMachine, GameplayPresenter, gameplayView);

            // 6. Subscribe to match state routing
            EventBus.Subscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
            EventBus.Subscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
        }

        private void Start()
        {
            // Default to LobbyBrowserState on startup
            StateMachine.ChangeState(lobbyBrowserState);
        }

        private void Update()
        {
            StateMachine?.Update();
        }

        private void OnDestroy()
        {
            if (EventBus != null)
            {
                EventBus.Unsubscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
                EventBus.Unsubscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            }
        }

        // ── Real-Time Match State Router ────────────────────────────────────
        private void HandleMatchStateChanged(MatchStateChangedEvent evt)
        {
            RouteMatchState(evt.State);
        }

        private void HandleRoomStateUpdated(RoomStateUpdatedEvent evt)
        {
            if (evt?.RoomState != null)
            {
                RouteMatchState(evt.RoomState.MatchState);
            }
        }

        private void RouteMatchState(MatchState state)
        {
            switch (state)
            {
                case MatchState.WAITING:
                    if (LobbyService.CurrentRoom != null && !(StateMachine.CurrentState is LobbyRoomState))
                    {
                        StateMachine.ChangeState(lobbyRoomState);
                    }
                    break;

                case MatchState.PREPARING:
                    if (!(StateMachine.CurrentState is PreparingState))
                    {
                        StateMachine.ChangeState(preparingState);
                    }
                    break;

                case MatchState.SELECTING_SEEKER:
                    if (!(StateMachine.CurrentState is SelectingSeekerState))
                    {
                        StateMachine.ChangeState(selectingSeekerState);
                    }
                    break;

                case MatchState.LOADING_MAP:
                    if (!(StateMachine.CurrentState is LoadingMapState))
                    {
                        StateMachine.ChangeState(loadingMapState);
                    }
                    break;

                case MatchState.HIDE_COUNTDOWN:
                    if (!(StateMachine.CurrentState is RoleAnnouncementState))
                    {
                        StateMachine.ChangeState(roleAnnouncementState);
                    }
                    break;

                case MatchState.SEEKING:
                    if (!(StateMachine.CurrentState is SeekingState))
                    {
                        StateMachine.ChangeState(seekingState);
                    }
                    break;

                case MatchState.FINISHED:
                    if (!(StateMachine.CurrentState is FinishedState))
                    {
                        StateMachine.ChangeState(finishedState);
                    }
                    break;

                case MatchState.CLOSING:
                case MatchState.DESTROYED:
                    if (LobbyService.CurrentRoom == null && !(StateMachine.CurrentState is LobbyBrowserState))
                    {
                        StateMachine.ChangeState(lobbyBrowserState);
                    }
                    break;
            }
        }
    }
}
