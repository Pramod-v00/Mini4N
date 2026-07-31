using System;
using UnityEngine;
using Utilities;
using MinigamePlatform.Gameplay.DTOs;
using MinigamePlatform.Gameplay.Events;
using MinigamePlatform.Gameplay.Services;

namespace MinigamePlatform.Gameplay.Controllers
{
    /// <summary>
    /// Character controller for networked players (both local and remote).
    ///
    /// ARCHITECTURAL RULES:
    /// - Local player collects movement input and feeds position to heartbeat service.
    /// - Remote players interpolate strictly from authoritative backend PlayerPositionEvents.
    /// - Tag elimination and Push impulses are triggered EXCLUSIVELY by backend events.
    /// - No local determination of tag hits, push collisions, or winner state.
    /// </summary>
    public class PlayerNetworkController : MonoBehaviour
    {
        [Header("Identity & Role")]
        [SerializeField] private long userId;
        [SerializeField] private bool isLocalPlayer;
        [SerializeField] private bool isSeeker;
        [SerializeField] private bool isEliminated;

        [Header("Movement & Interpolation")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float interpolationSpeed = 10f;
        [SerializeField] private CharacterController characterController;

        [Header("Visuals & Effects")]
        [SerializeField] private GameObject playerModel;
        [SerializeField] private GameObject seekerBadge;
        [SerializeField] private ParticleSystem tagEffect;
        [SerializeField] private ParticleSystem pushEffect;

        private Vector3 targetPosition;
        private EventBus eventBus;
        private GameplayService gameplayService;

        public long UserId => userId;
        public bool IsLocalPlayer => isLocalPlayer;
        public bool IsSeeker => isSeeker;
        public bool IsEliminated => isEliminated;

        public void Initialize(long userId, bool isLocalPlayer, bool isSeeker, EventBus eventBus, GameplayService gameplayService)
        {
            this.userId = userId;
            this.isLocalPlayer = isLocalPlayer;
            this.isSeeker = isSeeker;
            this.eventBus = eventBus;
            this.gameplayService = gameplayService;
            this.isEliminated = false;

            targetPosition = transform.position;

            if (seekerBadge != null)
            {
                seekerBadge.SetActive(isSeeker);
            }

            if (eventBus != null)
            {
                eventBus.Subscribe<PlayerPositionEvent>(HandlePlayerPosition);
                eventBus.Subscribe<PlayerTaggedEvent>(HandlePlayerTagged);
                eventBus.Subscribe<PlayerPushedEvent>(HandlePlayerPushed);
            }
        }

        private void OnDestroy()
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<PlayerPositionEvent>(HandlePlayerPosition);
                eventBus.Unsubscribe<PlayerTaggedEvent>(HandlePlayerTagged);
                eventBus.Unsubscribe<PlayerPushedEvent>(HandlePlayerPushed);
            }
        }

        private void Update()
        {
            if (isEliminated) return;

            if (isLocalPlayer)
            {
                ProcessLocalInput();
            }
            else
            {
                InterpolateRemotePosition();
            }
        }

        private void ProcessLocalInput()
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            Vector3 moveDirection = new Vector3(horizontal, 0f, vertical).normalized;
            if (moveDirection.sqrMagnitude > 0.01f)
            {
                Vector3 moveDelta = moveDirection * (moveSpeed * Time.deltaTime);

                if (characterController != null)
                {
                    characterController.Move(moveDelta);
                }
                else
                {
                    transform.position += moveDelta;
                }

                // Rotate towards movement direction
                Quaternion targetRot = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 15f);
            }
        }

        private void InterpolateRemotePosition()
        {
            // Smoothly move remote player transform to last authoritative position received from server
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * interpolationSpeed);
        }

        // ── Authoritative Backend Event Handlers ────────────────────────────

        private void HandlePlayerPosition(PlayerPositionEvent evt)
        {
            if (evt.Position != null && evt.Position.UserId == userId && !isLocalPlayer)
            {
                targetPosition = new Vector3((float)evt.Position.X, (float)evt.Position.Y, (float)evt.Position.Z);
            }
        }

        private void HandlePlayerTagged(PlayerTaggedEvent evt)
        {
            // Authoritative server notification that target player was tagged
            if (evt.TargetUserId == userId)
            {
                isEliminated = true;

                if (tagEffect != null)
                {
                    tagEffect.Play();
                }

                if (playerModel != null)
                {
                    playerModel.SetActive(false); // Hide hider model when server confirms tag
                }

                Debug.Log($"[PlayerNetworkController] Player {userId} officially ELIMINATED by seeker {evt.SeekerUserId} (Server Event).");
            }
        }

        private void HandlePlayerPushed(PlayerPushedEvent evt)
        {
            // Authoritative server notification that target player was pushed
            if (evt.Push != null && evt.Push.TargetUserId == userId)
            {
                Vector3 impulse = new Vector3((float)evt.Push.ImpulseX, (float)evt.Push.ImpulseY, (float)evt.Push.ImpulseZ);

                if (pushEffect != null)
                {
                    pushEffect.Play();
                }

                // Apply visual impulse offset
                if (characterController != null)
                {
                    characterController.Move(impulse * Time.deltaTime);
                }
                else
                {
                    transform.position += impulse * 0.1f;
                }

                Debug.Log($"[PlayerNetworkController] Player {userId} PUSHED by player {evt.Push.PusherUserId} with impulse {impulse} (Server Event).");
            }
        }
    }
}
