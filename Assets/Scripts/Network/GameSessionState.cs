using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using TheLastHouse.Core;
using TheLastHouse.Data;

namespace TheLastHouse.Network
{
    /// <summary>
    /// Server-authoritative match state: private lobby slots, ghost configuration,
    /// puzzle progress, escape condition and jumpscare broadcasts.
    /// Spawned by GameNetworkManager on the host with destroyWithScene = false.
    /// </summary>
    public class GameSessionState : NetworkBehaviour
    {
        public const int SlotCount = GameConfig.MaxPlayers;

        // NGO ILPP discovers NetworkVariables from explicit fields, not arrays of NetworkVariable<T>.
        public readonly NetworkVariable<LobbySlot> Slot0 = new NetworkVariable<LobbySlot>(EmptySlot());
        public readonly NetworkVariable<LobbySlot> Slot1 = new NetworkVariable<LobbySlot>(EmptySlot());
        public readonly NetworkVariable<LobbySlot> Slot2 = new NetworkVariable<LobbySlot>(EmptySlot());
        public readonly NetworkVariable<LobbySlot> Slot3 = new NetworkVariable<LobbySlot>(EmptySlot());
        public readonly NetworkVariable<LobbySlot> Slot4 = new NetworkVariable<LobbySlot>(EmptySlot());
        public NetworkVariable<LobbySlot>[] Slots { get; private set; }

        private static LobbySlot EmptySlot()
        {
            LobbySlot empty = new LobbySlot();
            empty.ClientId = ulong.MaxValue;
            empty.Name = "";
            empty.IsConnected = false;
            return empty;
        }
        public readonly NetworkVariable<FixedString128Bytes> RoomCode =
            new NetworkVariable<FixedString128Bytes>(new FixedString128Bytes(""));
        public readonly NetworkVariable<int> GhostCount = new NetworkVariable<int>(3);
        public readonly NetworkVariable<int> Difficulty = new NetworkVariable<int>(1);
        public readonly NetworkVariable<int> LevelSeed = new NetworkVariable<int>(1947);
        public readonly NetworkVariable<int> ActiveGhostMask = new NetworkVariable<int>(7);
        public readonly NetworkVariable<int> Phase = new NetworkVariable<int>((int)GamePhase.Lobby);
        public readonly NetworkVariable<int> KeysFound = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> FusesInstalled = new NetworkVariable<int>(0);
        public readonly NetworkVariable<bool> GatePowered = new NetworkVariable<bool>(false);
        public readonly NetworkVariable<int> EscapedCount = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> DownedCount = new NetworkVariable<int>(0);
        public readonly NetworkVariable<FixedString128Bytes> Objective =
            new NetworkVariable<FixedString128Bytes>(new FixedString128Bytes("Find the key and escape together."));

        public event Action OnSlotsChanged;
        public event Action OnStateChanged;
        public event Action<int, ulong> OnJumpscareReceived;
        public event Action<string> OnToastReceived;

        private readonly Dictionary<ulong, int> clientToSlot = new Dictionary<ulong, int>();

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            GameNetworkManager net = GameNetworkManager.Instance;
            if (net != null) net.AssignSessionState(this);
        }

        public override void OnNetworkDespawn()
        {
            GameNetworkManager net = GameNetworkManager.Instance;
            if (net != null && net.SessionState == this) net.AssignSessionState(null);
            base.OnNetworkDespawn();
        }

        private void Awake()
        {
            LobbySlot.EnsureNetworkVariableEquality();
            Slots = new NetworkVariable<LobbySlot>[] { Slot0, Slot1, Slot2, Slot3, Slot4 };
            for (int i = 0; i < SlotCount; i++)
            {
                Slots[i].OnValueChanged += delegate(LobbySlot a, LobbySlot b) { NotifySlots(); };
            }
            RoomCode.OnValueChanged += delegate(FixedString128Bytes a, FixedString128Bytes b) { NotifyState(); };
            GhostCount.OnValueChanged += delegate(int a, int b) { NotifyState(); };
            Difficulty.OnValueChanged += delegate(int a, int b) { NotifyState(); };
            ActiveGhostMask.OnValueChanged += delegate(int a, int b) { NotifyState(); };
            Phase.OnValueChanged += delegate(int a, int b) { NotifyState(); };
            KeysFound.OnValueChanged += delegate(int a, int b) { NotifyState(); };
            FusesInstalled.OnValueChanged += delegate(int a, int b) { NotifyState(); };
            GatePowered.OnValueChanged += delegate(bool a, bool b) { NotifyState(); };
            EscapedCount.OnValueChanged += delegate(int a, int b) { NotifyState(); };
            Objective.OnValueChanged += delegate(FixedString128Bytes a, FixedString128Bytes b) { NotifyState(); };
        }

        private void NotifySlots() { if (OnSlotsChanged != null) OnSlotsChanged(); }
        private void NotifyState() { if (OnStateChanged != null) OnStateChanged(); }

        /// <summary>Called on server right after this NetworkObject spawns.</summary>
        public void InitializeServer(string code, int ghostCount, int difficulty, int seed, List<GhostType> ghosts)
        {
            if (!IsServer) return;
            RoomCode.Value = new FixedString128Bytes(code ?? "TLH-00");
            GhostCount.Value = Mathf.Clamp(ghostCount, GameConfig.MinGhosts, GameConfig.MaxGhosts);
            Difficulty.Value = Mathf.Clamp(difficulty, 0, 2);
            LevelSeed.Value = seed;
            ActiveGhostMask.Value = BuildMask(ghosts);
            Phase.Value = (int)GamePhase.Lobby;
            SetObjective("Find the key and escape together.");
        }

        private static int BuildMask(List<GhostType> ghosts)
        {
            int mask = 0;
            if (ghosts != null)
            {
                for (int i = 0; i < ghosts.Count; i++)
                {
                    int idx = (int)ghosts[i];
                    if (idx >= 0 && idx < 5) mask |= (1 << idx);
                }
            }
            if (mask == 0) mask = 7;
            return mask;
        }

        public bool IsGhostActive(GhostType type)
        {
            return (ActiveGhostMask.Value & (1 << (int)type)) != 0;
        }

        public LobbySlot[] GetSlots()
        {
            LobbySlot[] copy = new LobbySlot[SlotCount];
            for (int i = 0; i < SlotCount; i++) copy[i] = Slots[i].Value;
            return copy;
        }

        public LobbySlot FindSlot(ulong clientId)
        {
            LobbySlot[] slots = GetSlots();
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsConnected && slots[i].ClientId == clientId) return slots[i];
            }
            return new LobbySlot();
        }

        public void RegisterConnectedPlayer(ulong clientId)
        {
            if (!IsServer) return;
            if (clientToSlot.ContainsKey(clientId)) return;

            for (int i = 0; i < SlotCount; i++)
            {
                if (Slots[i].Value.IsConnected) continue;
                LobbySlot slot = Slots[i].Value;
                slot.ClientId = clientId;
                slot.IsConnected = true;
                slot.IsHost = (i == 0);
                slot.IsReady = (i == 0); // host is always ready
                slot.AvatarId = (byte)i;
                if (string.IsNullOrEmpty(slot.Name)) slot.Name = "Survivor " + (i + 1);
                Slots[i].Value = slot;
                clientToSlot[clientId] = i;
                NotifySlots();
                return;
            }
            Debug.LogWarning("[THE LAST HOUSE] Room full; rejecting client " + clientId);
        }

        public void UnregisterConnectedPlayer(ulong clientId)
        {
            if (!IsServer) return;
            int index;
            if (!clientToSlot.TryGetValue(clientId, out index)) return;
            LobbySlot slot = Slots[index].Value;
            slot.IsConnected = false;
            slot.IsReady = false;
            slot.ClientId = ulong.MaxValue;
            Slots[index].Value = slot;
            clientToSlot.Remove(clientId);
            NotifySlots();
        }

        [ServerRpc(RequireOwnership = false)]
        public void SetDisplayNameServerRpc(FixedString32Bytes name, ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer) return;
            int index;
            if (!clientToSlot.TryGetValue(p.Receive.SenderClientId, out index)) return;
            LobbySlot slot = Slots[index].Value;
            string clean = (name.ToString() ?? "").Trim();
            if (clean.Length > 18) clean = clean.Substring(0, 18);
            if (clean.Length == 0) clean = "Survivor " + (index + 1);
            slot.Name = clean;
            Slots[index].Value = slot;
        }

        [ServerRpc(RequireOwnership = false)]
        public void ToggleReadyServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer) return;
            int index;
            if (!clientToSlot.TryGetValue(p.Receive.SenderClientId, out index)) return;
            if (index == 0) return; // host is always ready
            LobbySlot slot = Slots[index].Value;
            slot.IsReady = !slot.IsReady;
            Slots[index].Value = slot;
        }

        [ServerRpc(RequireOwnership = false)]
        public void ConfigureGhostSelectionServerRpc(int ghostCount, int difficulty, int seed, ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer || p.Receive.SenderClientId != 0) return; // host only
            GhostCount.Value = Mathf.Clamp(ghostCount, GameConfig.MinGhosts, GameConfig.MaxGhosts);
            Difficulty.Value = Mathf.Clamp(difficulty, 0, 2);
            LevelSeed.Value = seed;
            int mask = 0;
            for (int i = 0; i < GhostCount.Value; i++) mask |= (1 << i);
            ActiveGhostMask.Value = mask;
        }

        public bool AllConnectedPlayersReady()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (Slots[i].Value.IsConnected && !Slots[i].Value.IsReady) return false;
            }
            return true;
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestOpenGhostSelectionServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer || p.Receive.SenderClientId != 0) return;
            if (!AllConnectedPlayersReady()) return;
            Phase.Value = (int)GamePhase.GhostSelection;
            OpenGhostSelectionClientRpc();
        }

        [ClientRpc]
        private void OpenGhostSelectionClientRpc()
        {
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.LoadGhostSelection();
        }
        [ServerRpc(RequireOwnership = false)]
        public void StartGameServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer || p.Receive.SenderClientId != 0) return;
            if (!AllConnectedPlayersReady()) return;
            KeysFound.Value = 0;
            FusesInstalled.Value = 0;
            GatePowered.Value = false;
            EscapedCount.Value = 0;
            DownedCount.Value = 0;
            SetObjective("Find 2 mansion keys and 2 fuses. All 5 players must escape together.");
            Phase.Value = (int)GamePhase.Loading;
            GameBootstrap boot = GameBootstrap.Instance;
            if (boot != null)
            {
                boot.Session.GhostCount = GhostCount.Value;
                boot.Session.Difficulty = (Difficulty)Difficulty.Value;
                boot.Session.LevelSeed = LevelSeed.Value;
                boot.Session.ActiveGhosts.Clear();
                for (int i = 0; i < 5; i++)
                {
                    if (IsGhostActive((GhostType)i)) boot.Session.ActiveGhosts.Add((GhostType)i);
                }
            }
            GameNetworkManager net = GameNetworkManager.Instance;
            if (net != null && net.SessionState != null)
            {
                net.SessionState.Phase.Value = (int)GamePhase.Playing;
            }
            LoadGameplayClientRpc();
        }

        [ClientRpc]
        private void LoadGameplayClientRpc()
        {
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.LoadGameplay();
        }

        [ServerRpc(RequireOwnership = false)]
        public void ReportKeyCollectedServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer) return;
            KeysFound.Value = Mathf.Min(GameConfig.KeysRequired, KeysFound.Value + 1);
            UpdateObjectiveServer();
        }

        [ServerRpc(RequireOwnership = false)]
        public void ReportFuseCollectedServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer) return;
            FusesInstalled.Value = Mathf.Min(GameConfig.FusesRequired, FusesInstalled.Value + 1);
            if (FusesInstalled.Value >= GameConfig.FusesRequired)
            {
                GatePowered.Value = true;
                ToastAllClientRpc(new FixedString128Bytes("THE ESCAPE GATE HAS POWER. GET EVERYONE OUT."));
            }
            UpdateObjectiveServer();
        }

        [ServerRpc(RequireOwnership = false)]
        public void ReportPlayerDownedServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer) return;
            DownedCount.Value++;
            GameEvents.Downed("Survivor");
            if (DownedCount.Value >= ConnectedPlayerCount())
            {
                Phase.Value = (int)GamePhase.Results;
                GameEvents.GameOver();
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void ReportPlayerEscapedServerRpc(ServerRpcParams p = default(ServerRpcParams))
        {
            if (!IsServer) return;
            EscapedCount.Value++;
            if (EscapedCount.Value >= GameConfig.MaxPlayers && ConnectedPlayerCount() == GameConfig.MaxPlayers)
            {
                Phase.Value = (int)GamePhase.Results;
                SetObjective("ALL FIVE SURVIVORS ESCAPED.");
                GameEvents.Escaped();
                ToastAllClientRpc(new FixedString128Bytes("ALL FIVE SURVIVORS ESCAPED THE LAST HOUSE."));
            }
            else
            {
                SetObjective("Waiting for remaining survivors at the gate (" + EscapedCount.Value + "/5).");
            }
        }

        public void CompleteTeamEscape()
        {
            if (!IsServer) return;
            EscapedCount.Value = GameConfig.MaxPlayers;
            Phase.Value = (int)GamePhase.Results;
            SetObjective("ALL FIVE SURVIVORS ESCAPED.");
            GameEvents.Escaped();
            ToastAllClientRpc(new FixedString128Bytes("ALL FIVE SURVIVORS ESCAPED THE LAST HOUSE."));
        }

        public void FailTeamEscape()
        {
            if (!IsServer) return;
            Phase.Value = (int)GamePhase.Results;
            SetObjective("THE HOUSE CLAIMED THE TEAM.");
            GameEvents.GameOver();
            ToastAllClientRpc(new FixedString128Bytes("NOT EVERYONE MADE IT OUT."));
        }
        public int ConnectedPlayerCount()
        {
            int count = 0;
            for (int i = 0; i < SlotCount; i++) if (Slots[i].Value.IsConnected) count++;
            return count;
        }

        public void RefreshObjectiveOnServer()
        {
            if (!IsServer) return;
            UpdateObjectiveServer();
        }

        private void UpdateObjectiveServer()
        {
            string obj = "Keys " + KeysFound.Value + "/" + GameConfig.KeysRequired +
                         " | Fuses " + FusesInstalled.Value + "/" + GameConfig.FusesRequired;
            if (GatePowered.Value)
            {
                obj += " | Reach the gate with ALL 5 players!";
            }
            else
            {
                obj += " | Find the key and escape together.";
            }
            SetObjective(obj);
        }

        private void SetObjective(string text)
        {
            Objective.Value = new FixedString128Bytes(text);
        }

        public void BroadcastJumpscare(int ghostType, ulong targetClientId)
        {
            if (!IsServer) return;
            PlayJumpscareClientRpc(ghostType, targetClientId);
        }

        [ClientRpc]
        private void PlayJumpscareClientRpc(int ghostType, ulong targetClientId)
        {
            if (OnJumpscareReceived != null) OnJumpscareReceived(ghostType, targetClientId);
            if (NetworkManager.Singleton != null && targetClientId == NetworkManager.Singleton.LocalClientId)
            {
                GameEvents.Jumpscare((GhostType)ghostType);
            }
        }

        public void BroadcastToast(string message)
        {
            if (!IsServer) return;
            ToastAllClientRpc(new FixedString128Bytes(message));
        }

        [ClientRpc]
        private void ToastAllClientRpc(FixedString128Bytes message)
        {
            string text = message.ToString();
            GameEvents.Toast(text);
            if (OnToastReceived != null) OnToastReceived(text);
        }
    }
}
