using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using TheLastHouse.Data;

namespace TheLastHouse.Network
{
    /// <summary>
    /// Replicated per-player state (health, battery, stamina, noise, items, stance).
    /// Owner simulates locally and syncs at a low rate; the host owns damage and vital state.
    /// </summary>
    public class PlayerNetworkState : NetworkBehaviour
    {
        public readonly NetworkVariable<float> Health = new NetworkVariable<float>(GameConfig.MaxHealth);
        public readonly NetworkVariable<float> Battery = new NetworkVariable<float>(GameConfig.MaxBattery);
        public readonly NetworkVariable<float> Stamina = new NetworkVariable<float>(100f);
        public readonly NetworkVariable<float> Noise = new NetworkVariable<float>(0f);
        public readonly NetworkVariable<bool> FlashlightOn = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<bool> Crouching = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<bool> Sprinting = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<int> KeysHeld = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> FusesHeld = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> VitalState = new NetworkVariable<int>((int)PlayerVitalState.Alive);
        public readonly NetworkVariable<FixedString32Bytes> PlayerName = new NetworkVariable<FixedString32Bytes>(new FixedString32Bytes("Survivor"));

        public event Action<float, int> OnDamaged;
        public event Action<int> OnVitalChanged;

        private void Awake()
        {
            VitalState.OnValueChanged += delegate(int a, int b)
            {
                if (OnVitalChanged != null) OnVitalChanged(b);
            };
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (IsServer)
            {
                GameSessionState session = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
                if (session != null)
                {
                    LobbySlot slot = session.FindSlot(OwnerClientId);
                    if (!string.IsNullOrEmpty(slot.Name)) PlayerName.Value = new FixedString32Bytes(slot.Name);
                }
            }
        }

        /// <summary>Called by owner at ~4 Hz to keep AI senses and HUD in sync without flooding bandwidth.</summary>
        [ServerRpc]
        public void SyncVitalsServerRpc(float battery, float stamina, float noise, bool flashlight, bool crouching, bool sprinting)
        {
            if (!IsServer) return;
            Battery.Value = Mathf.Clamp(battery, 0f, GameConfig.MaxBattery);
            Stamina.Value = Mathf.Clamp(stamina, 0f, 100f);
            Noise.Value = Mathf.Clamp(noise, 0f, 1f);
            FlashlightOn.Value = flashlight;
            Crouching.Value = crouching;
            Sprinting.Value = sprinting;
        }

        [ServerRpc]
        public void CollectItemServerRpc(int kind)
        {
            if (!IsServer) return;
            if (kind == (int)InteractableKind.Key) KeysHeld.Value++;
            else if (kind == (int)InteractableKind.Fuse) FusesHeld.Value++;
            else if (kind == (int)InteractableKind.Battery)
            {
                Battery.Value = Mathf.Min(GameConfig.MaxBattery, Battery.Value + GameConfig.BatteryPickupAmount);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void ApplyGhostDamageServerRpc(float amount, int ghostType)
        {
            if (!IsServer) return;
            if (VitalState.Value != (int)PlayerVitalState.Alive) return;
            Health.Value = Mathf.Max(0f, Health.Value - amount);
            PlayDamageFeedbackClientRpc(amount, ghostType);
            if (Health.Value <= 0f)
            {
                VitalState.Value = (int)PlayerVitalState.Downed;
                GameSessionState session = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
                if (session != null) session.ReportPlayerDownedServerRpc();
            }
        }

        [ClientRpc]
        private void PlayDamageFeedbackClientRpc(float amount, int ghostType)
        {
            if (OnDamaged != null) OnDamaged(amount, ghostType);
        }

        [ServerRpc]
        public void ReportEscapedServerRpc()
        {
            if (!IsServer) return;
            if (VitalState.Value == (int)PlayerVitalState.Alive)
            {
                VitalState.Value = (int)PlayerVitalState.Escaped;
            }
            GameSessionState session = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
            if (session != null) session.ReportPlayerEscapedServerRpc();
        }
    }
}
