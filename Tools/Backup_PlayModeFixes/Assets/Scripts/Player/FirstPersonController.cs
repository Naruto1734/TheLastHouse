using UnityEngine;
using Unity.Netcode;
using TheLastHouse.Core;
using TheLastHouse.Data;
using TheLastHouse.Network;

namespace TheLastHouse.Player
{
    /// <summary>
    /// First-person owner-authoritative controller with server sanity validation.
    /// Uses CharacterController for 3D collision/physics and NetworkTransform for replication.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerNetworkState))]
    [DisallowMultipleComponent]
    public class FirstPersonController : NetworkBehaviour
    {
        [Header("References")]
        public Transform CameraPivot;
        public Camera PlayerCamera;
        public AudioSource FootstepAudio;
        public AudioClip[] FootstepClips;
        public MobileInputController InputSource;
        public FlashlightController Flashlight;
        public PlayerInteractor Interactor;

        [Header("Movement")]
        public float Gravity = 18f;
        public float StepIntervalWalk = 1.55f;
        public float StepIntervalRun = 1.18f;
        public float StepIntervalCrouch = 1.95f;
        public float HeadBobAmount = 0.022f;
        public float EyeHeightStanding = 1.58f;
        public float EyeHeightCrouching = 0.96f;

        private CharacterController controller;
        private PlayerNetworkState vitals;
        private float yaw;
        private float pitch;
        private float verticalVelocity;
        private float stepDistance;
        private float bobPhase;
        private float eyeHeight;
        private float syncTimer;
        private float validateTimer;
        private Vector3 lastServerPosition;
        private float lastServerYaw;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            vitals = GetComponent<PlayerNetworkState>();
            controller.height = GameConfig.PlayerHeight;
            controller.radius = GameConfig.PlayerRadius;
            controller.stepOffset = 0.32f;
            controller.slopeLimit = 48f;
            eyeHeight = EyeHeightStanding;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            enabled = IsOwner;
            if (!IsOwner)
            {
                if (PlayerCamera != null) PlayerCamera.gameObject.SetActive(false);
                return;
            }
            if (CameraPivot == null && PlayerCamera != null) CameraPivot = PlayerCamera.transform.parent;
            if (InputSource == null) InputSource = MobileInputController.Instance;
            if (InputSource == null)
            {
                GameObject inputGo = new GameObject("InputHub");
                InputSource = inputGo.AddComponent<MobileInputController>();
            }
            if (FootstepAudio == null) FootstepAudio = GetComponent<AudioSource>();
            if (Flashlight == null) Flashlight = GetComponent<FlashlightController>();
            if (Interactor == null) Interactor = GetComponent<PlayerInteractor>();

            lastServerPosition = transform.position;
            lastServerYaw = yaw;
            if (PlayerCamera != null)
            {
                PlayerCamera.gameObject.SetActive(true);
                PlayerCamera.fieldOfView = 72f;
                PlayerCamera.nearClipPlane = 0.07f;
                PlayerCamera.farClipPlane = 65f;
            }
            // Exactly one AudioListener must be active: disable the placeholder scene camera's
            // listener when the local first-person player rig spawns.
            AudioListener ownListener = PlayerCamera != null ? PlayerCamera.GetComponent<AudioListener>() : null;
            AudioListener[] listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i] != ownListener) listeners[i].enabled = false;
            }
            if (ownListener != null) ownListener.enabled = true;
            if (vitals != null)
            {
                vitals.OnVitalChanged += HandleVitalChanged;
            }
            GameSessionState session = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
            GameEvents.Objective(session != null ? session.Objective.Value.ToString() : "Find the key and escape together.");
        }

        private void OnDestroy()
        {
            if (vitals != null) vitals.OnVitalChanged -= HandleVitalChanged;
        }

        private void HandleVitalChanged(int state)
        {
            if (state == (int)PlayerVitalState.Downed)
            {
                GameEvents.Toast("YOU ARE DOWN. YOUR TEAM MUST ESCAPE.");
            }
        }

        private void Update()
        {
            if (!IsOwner || InputSource == null) return;
            bool alive = vitals == null || vitals.VitalState.Value == (int)PlayerVitalState.Alive;

            // Look
            yaw += InputSource.LookDelta.x;
            pitch = Mathf.Clamp(pitch - InputSource.LookDelta.y, -82f, 82f);
            InputSource.ClearLook();
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (CameraPivot != null) CameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            // One-shot input requests
            if (InputSource.PauseRequested) GameEvents.PauseToggle();
            if (InputSource.FlashlightRequested && Flashlight != null && alive)
            {
                Flashlight.Toggle();
            }
            if (InputSource.InteractRequested && Interactor != null && alive)
            {
                Interactor.TryInteract();
            }
            InputSource.ClearFrameRequests();

            // Locomotion
            float stamina = vitals != null ? vitals.Stamina.Value : 100f;
            bool wantsRun = InputSource.RunHeld && InputSource.MoveInput.sqrMagnitude > 0.1f &&
                            !InputSource.CrouchToggled && stamina > 2f;
            bool crouching = InputSource.CrouchToggled;
            float targetSpeed = crouching ? GameConfig.CrouchSpeed : (wantsRun ? GameConfig.SprintSpeed : GameConfig.WalkSpeed);
            Vector2 move = alive ? InputSource.MoveInput : Vector2.zero;
            Vector3 worldMove = transform.right * move.x + transform.forward * move.y;

            if (wantsRun && move.sqrMagnitude > 0.1f) stamina = Mathf.Max(0f, stamina - GameConfig.StaminaDrainPerSecond * Time.deltaTime);
            else stamina = Mathf.Min(100f, stamina + GameConfig.StaminaRegenPerSecond * Time.deltaTime);

            verticalVelocity -= Gravity * Time.deltaTime;
            Vector3 motion = (worldMove * targetSpeed) + (Vector3.up * verticalVelocity);
            CollisionFlags flags = controller.Move(motion * Time.deltaTime);
            if ((flags & CollisionFlags.Below) != 0) verticalVelocity = -2f;
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;

            // Crouch height + camera eye height
            float targetHeight = crouching ? GameConfig.CrouchHeight : GameConfig.PlayerHeight;
            controller.height = Mathf.Lerp(controller.height, targetHeight, Mathf.Clamp01(Time.deltaTime * 10f));
            float targetEye = crouching ? EyeHeightCrouching : EyeHeightStanding;
            float speed01 = worldMove.sqrMagnitude > 0.01f ? move.magnitude : 0f;
            bobPhase += Time.deltaTime * (wantsRun ? 11f : 7.5f) * speed01;
            float bob = Mathf.Sin(bobPhase) * HeadBobAmount * speed01;
            eyeHeight = Mathf.Lerp(eyeHeight, targetEye, Mathf.Clamp01(Time.deltaTime * 10f));
            if (CameraPivot != null)
            {
                Vector3 lp = CameraPivot.localPosition;
                lp.y = eyeHeight + bob;
                CameraPivot.localPosition = lp;
            }

            // Footsteps and noise emission
            float moved = worldMove.magnitude * targetSpeed * Time.deltaTime;
            stepDistance += moved;
            float interval = crouching ? StepIntervalCrouch : (wantsRun ? StepIntervalRun : StepIntervalWalk);
            if (stepDistance >= interval && controller.isGrounded && speed01 > 0.1f)
            {
                stepDistance = 0f;
                PlayFootstep(crouching, wantsRun);
            }
            float noise = speed01 <= 0.05f ? 0f : (crouching ? 0.08f : (wantsRun ? 0.95f : 0.36f));

            // Sync to server at low frequency
            syncTimer += Time.deltaTime;
            if (syncTimer >= 0.25f && vitals != null)
            {
                syncTimer = 0f;
                float battery = Flashlight != null ? Flashlight.Battery : GameConfig.MaxBattery;
                bool lightOn = Flashlight != null && Flashlight.IsOn;
                vitals.SyncVitalsServerRpc(battery, stamina, noise, lightOn, crouching, wantsRun);
            }
            validateTimer += Time.deltaTime;
            if (validateTimer >= 0.2f)
            {
                validateTimer = 0f;
                SubmitPositionServerRpc(transform.position, yaw);
            }
        }

        private void PlayFootstep(bool crouching, bool running)
        {
            if (FootstepAudio == null || FootstepClips == null || FootstepClips.Length == 0) return;
            int idx = Random.Range(0, FootstepClips.Length);
            FootstepAudio.clip = FootstepClips[idx];
            FootstepAudio.pitch = (running ? 1.12f : (crouching ? 0.82f : 0.96f)) + Random.Range(-0.07f, 0.07f);
            FootstepAudio.volume = crouching ? 0.22f : (running ? 0.75f : 0.48f);
            FootstepAudio.Play();
        }

        [ServerRpc]
        private void SubmitPositionServerRpc(Vector3 clientPosition, float clientYaw)
        {
            if (!IsServer) return;
            float dt = Mathf.Max(0.12f, validateTimer);
            float maxDelta = GameConfig.SprintSpeed * dt * 1.6f + 0.45f;
            if (Vector3.Distance(clientPosition, lastServerPosition) > maxDelta)
            {
                CorrectPositionClientRpc(lastServerPosition, lastServerYaw);
                return;
            }
            lastServerPosition = clientPosition;
            lastServerYaw = clientYaw;
        }

        [ClientRpc]
        private void CorrectPositionClientRpc(Vector3 validPosition, float validYaw)
        {
            if (!IsOwner) return;
            transform.position = validPosition;
            yaw = validYaw;
        }
    }
}
