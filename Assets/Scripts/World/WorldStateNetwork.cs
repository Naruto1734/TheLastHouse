using System;
using System.Collections.Generic;
using TheLastHouse.Audio;
using TheLastHouse.Network;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using TheLastHouse.Data;

namespace TheLastHouse.World
{
    /// <summary>
    /// Server-authoritative world interaction state shared by all 5 clients.
    /// 64-bit bitmasks avoid spawning dozens of NetworkObjects for doors and pickups,
    /// keeping mobile CPU and bandwidth low.
    /// </summary>
    public class WorldStateNetwork : NetworkBehaviour
    {
        public static WorldStateNetwork Instance;

        // LevelBuilder assigns ground-floor interior doors 1, 2, 3 as locked.
        public const int FirstLockedDoorId = 1;
        public const int LastLockedDoorId = 3;

        public static int RequiredKeysForDoor(int doorId)
        {
            return doorId <= FirstLockedDoorId ? 1 : 2;
        }

        public readonly NetworkVariable<ulong> DoorOpenMask = new NetworkVariable<ulong>(0);
        public readonly NetworkVariable<ulong> PickupTakenMask = new NetworkVariable<ulong>(0);
        public readonly NetworkVariable<ulong> PuzzleSolvedMask = new NetworkVariable<ulong>(0);
        public readonly NetworkVariable<bool> FusePowered = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<FixedString128Bytes> GateStatus =
            new NetworkVariable<FixedString128Bytes>(new FixedString128Bytes("LOCKED"));

        public event Action OnWorldChanged;

        public Vector3 escapeGatePosition;

        private void Awake()
        {
            Instance = this;
            DoorOpenMask.OnValueChanged += delegate(ulong a, ulong b) { Notify(); };
            PickupTakenMask.OnValueChanged += delegate(ulong a, ulong b) { Notify(); };
            PuzzleSolvedMask.OnValueChanged += delegate(ulong a, ulong b) { Notify(); };
            FusePowered.OnValueChanged += delegate(bool a, bool b) { Notify(); };
            GateStatus.OnValueChanged += delegate(FixedString128Bytes a, FixedString128Bytes b) { Notify(); };
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Notify() { if (OnWorldChanged != null) OnWorldChanged(); }

        private static ulong Bit(int id)
        {
            return id >= 0 && id < 64 ? (1UL << id) : 0UL;
        }

        public bool IsDoorOpen(int id) { return (DoorOpenMask.Value & Bit(id)) != 0; }
        public bool IsPickupTaken(int id) { return (PickupTakenMask.Value & Bit(id)) != 0; }
        public bool IsPuzzleSolved(int id) { return (PuzzleSolvedMask.Value & Bit(id)) != 0; }

        [ServerRpc(RequireOwnership = false)]
        public void RequestToggleDoorServerRpc(int doorId, bool hasKey, ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer || doorId < 0 || doorId >= 64) return;
            // Locked doors are verified against the authoritative key count on the server.
            if (doorId >= FirstLockedDoorId && doorId <= LastLockedDoorId && !hasKey)
            {
                TheLastHouse.Network.GameSessionState session = TheLastHouse.Network.GameNetworkManager.Instance != null
                    ? TheLastHouse.Network.GameNetworkManager.Instance.SessionState : null;
                int required = RequiredKeysForDoor(doorId);
                if (session == null || session.KeysFound.Value < required)
                {
                    SendToastToClientClientRpc(new FixedString128Bytes("LOCKED. FIND A MANSION KEY."), p.Receive.SenderClientId);
                    return;
                }
            }
            ulong bit = Bit(doorId);
            ulong mask = DoorOpenMask.Value ^ bit;
            DoorOpenMask.Value = mask;
            PlayDoorSoundClientRpc((mask & bit) != 0);
        }

        [ClientRpc]
        private void PlayDoorSoundClientRpc(bool opening)
        {
            AudioManager am = AudioManager.Instance;
            if (am != null) am.PlayAtCamera(opening ? "door_open" : "door_close");
        }

        [ClientRpc]
        private void PlayPickupSoundClientRpc()
        {
            AudioManager am = AudioManager.Instance;
            if (am != null) am.PlayAtCamera("pickup");
        }

        [ClientRpc]
        private void SendToastToClientClientRpc(FixedString128Bytes message, ulong targetId)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == targetId)
            {
                TheLastHouse.Core.GameEvents.Toast(message.ToString());
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestTakePickupServerRpc(int pickupId, InteractableKind kind, ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer || pickupId < 0 || pickupId >= 64) return;
            if (IsPickupTaken(pickupId)) return;
            PickupTakenMask.Value |= Bit(pickupId);

            NetworkClient client;
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(p.Receive.SenderClientId, out client)) return;
            PlayerNetworkState player = client.PlayerObject != null ? client.PlayerObject.GetComponent<PlayerNetworkState>() : null;
            if (player != null) player.CollectItemServerRpc((int)kind);

            TheLastHouse.Network.GameSessionState session = TheLastHouse.Network.GameNetworkManager.Instance != null
                ? TheLastHouse.Network.GameNetworkManager.Instance.SessionState : null;
            if (session != null)
            {
                if (kind == InteractableKind.Key) session.ReportKeyCollectedServerRpc();
                else if (kind == InteractableKind.Fuse) session.ReportFuseCollectedServerRpc();
                else if (kind == InteractableKind.Battery)
                {
                    session.BroadcastToast("BATTERY PICKED UP (+45%).");
                }
            }
            PlayPickupSoundClientRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestSolveFuseBoxServerRpc(int puzzleId, ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer || puzzleId < 0 || puzzleId >= 64 || IsPuzzleSolved(puzzleId)) return;
            NetworkClient client;
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(p.Receive.SenderClientId, out client)) return;
            PlayerNetworkState player = client.PlayerObject != null ? client.PlayerObject.GetComponent<PlayerNetworkState>() : null;
            if (player == null || player.FusesHeld.Value < GameConfig.FusesRequired)
            {
                SendToastToClientClientRpc(new FixedString128Bytes("NEED 2 FUSES TO RESTORE GATE POWER."), p.Receive.SenderClientId);
                return;
            }
            PuzzleSolvedMask.Value |= Bit(puzzleId);
            FusePowered.Value = true;
            GateStatus.Value = new FixedString128Bytes("POWERED - ALL 5 PLAYERS REQUIRED");

            TheLastHouse.Network.GameSessionState session = TheLastHouse.Network.GameNetworkManager.Instance != null
                ? TheLastHouse.Network.GameNetworkManager.Instance.SessionState : null;
            if (session != null)
            {
                session.FusesInstalled.Value = GameConfig.FusesRequired;
                session.GatePowered.Value = true;
                session.RefreshObjectiveOnServer();
                session.BroadcastToast("GATE POWER RESTORED. GET ALL 5 SURVIVORS TO THE GATE.");
            }
            PlayDoorSoundClientRpc(true);
        }

        [ServerRpc(RequireOwnership = false)]
        public void ReportGatePositionServerRpc(Vector3 position)
        {
            if (!IsServer) return;
            escapeGatePosition = position;
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestTeamEscapeServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer) return;
            if (!FusePowered.Value)
            {
                SendToastToClientClientRpc(new FixedString128Bytes("THE GATE HAS NO POWER. RESTORE THE FUSE BOX."), p.Receive.SenderClientId);
                return;
            }
            if (NetworkManager.Singleton.ConnectedClients.Count < GameConfig.MaxPlayers)
            {
                SendToastToClientClientRpc(new FixedString128Bytes("ALL 5 PLAYERS MUST BE IN THE ROOM TO ESCAPE."), p.Receive.SenderClientId);
                return;
            }
            foreach (KeyValuePair<ulong, NetworkClient> pair in NetworkManager.Singleton.ConnectedClients)
            {
                if (pair.Value.PlayerObject == null) return;
                PlayerNetworkState ps = pair.Value.PlayerObject.GetComponent<PlayerNetworkState>();
                if (ps == null || ps.VitalState.Value != (int)PlayerVitalState.Alive) return;
                float dist = Vector3.Distance(pair.Value.PlayerObject.transform.position, escapeGatePosition);
                if (dist > 6.5f)
                {
                    SendToastToClientClientRpc(new FixedString128Bytes("NOT EVERYONE IS AT THE GATE YET."), p.Receive.SenderClientId);
                    return;
                }
            }
            TheLastHouse.Network.GameSessionState session = TheLastHouse.Network.GameNetworkManager.Instance != null
                ? TheLastHouse.Network.GameNetworkManager.Instance.SessionState : null;
            if (session != null) session.CompleteTeamEscape();
        }
    }
}
