using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using TheLastHouse.Core;
using TheLastHouse.Data;
using TheLastHouse.Ghosts;
using TheLastHouse.Player;
using TheLastHouse.World;

namespace TheLastHouse.Network
{
    /// <summary>
    /// Wires Netcode for GameObjects lifecycle events and owns server-authoritative
    /// session state. Add this component to the NetworkManager GameObject.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameNetworkManager : MonoBehaviour
    {
        public static GameNetworkManager Instance;

        [Header("Prefabs (optional - created at runtime if empty)")]
        public GameObject PlayerPrefab;
        public GameObject SessionStatePrefab;
        public GameObject GhostPrefab;
        public GameObject WorldStatePrefab;

        [Header("Local LAN development")]
        public string LocalHostIp = "127.0.0.1";
        public ushort LocalPort = 7777;

        public GameSessionState SessionState { get; private set; }

        public event Action<ulong> OnPlayerJoined;
        public event Action<ulong> OnPlayerLeft;

        private bool prefabsRegistered;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            RegisterPrefabs();
        }

        private void Start()
        {
            RegisterPrefabs();
        }

        private void RegisterPrefabs()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null) return;
            // Defensive fallback if a scene's NetworkConfig.NetworkTransport is unassigned.
            nm.NetworkConfig.NetworkTransport ??= nm.GetComponent<UnityTransport>();
            if (prefabsRegistered) return;
            prefabsRegistered = true;
            // NGO 2.14 enforces the 5-player cap (host + 4 clients) via connection approval.
            nm.NetworkConfig.ConnectionApproval = true;
            nm.ConnectionApprovalCallback += ApproveConnection;
            TryRegister(nm, ref PlayerPrefab, delegate(NetworkManager m) { return PlayerPrefabFactory.CreateAndRegister(m); });
            TryRegister(nm, ref GhostPrefab, delegate(NetworkManager m) { return GhostPrefabFactory.CreateAndRegister(m); });
            TryRegister(nm, ref WorldStatePrefab, delegate(NetworkManager m) { return WorldStatePrefabFactory.CreateAndRegister(m); });
            TryRegister(nm, ref SessionStatePrefab, delegate(NetworkManager m) { return SessionStatePrefabFactory.CreateAndRegister(m); });
            if (PlayerPrefab != null)
            {
                nm.NetworkConfig.PlayerPrefab = PlayerPrefab;
            }
            nm.OnServerStarted += HandleServerStarted;
            nm.OnClientStarted += HandleClientStarted;
            nm.OnClientConnectedCallback += HandleClientConnected;
            nm.OnClientDisconnectCallback += HandleClientDisconnect;
        }

        private static void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            NetworkManager nm = NetworkManager.Singleton;
            bool full = nm != null && nm.ConnectedClientsList.Count >= GameConfig.MaxPlayers;
            response.Approved = !full;
            response.CreatePlayerObject = !full;
            response.Reason = full ? "Room full (5 players maximum)." : null;
            response.Pending = false;
        }

        private static void TryRegister(NetworkManager nm, ref GameObject prefab, Func<NetworkManager, GameObject> factory)
        {
            if (prefab == null)
            {
                prefab = factory(nm);
                return;
            }
            // DefaultNetworkPrefabs.asset already registers all 4 authored prefabs on startup;
            // adding them again triggers NGO's duplicate GlobalObjectIdHash error.
            NetworkObject no = prefab.GetComponent<NetworkObject>();
            uint hash = 0u;
            if (no != null)
            {
                PropertyInfo hashProp = typeof(NetworkObject).GetProperty("GlobalObjectIdHash",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (hashProp != null) hash = (uint)hashProp.GetValue(no);
            }
            IReadOnlyList<NetworkPrefab> registered = nm.NetworkConfig.Prefabs.Prefabs;
            for (int i = 0; i < registered.Count; i++)
            {
                NetworkPrefab existing = registered[i];
                if (existing.Prefab == prefab || (hash != 0u && existing.SourcePrefabGlobalObjectIdHash == hash))
                    return;
            }
            try { nm.AddNetworkPrefab(prefab); }
            catch (Exception) { } // already registered in NetworkPrefabs list
        }

        public void AssignSessionState(GameSessionState state)
        {
            SessionState = state;
        }

        private void OnDestroy()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null) return;
            nm.OnServerStarted -= HandleServerStarted;
            nm.OnClientStarted -= HandleClientStarted;
            nm.OnClientConnectedCallback -= HandleClientConnected;
            nm.OnClientDisconnectCallback -= HandleClientDisconnect;
            nm.ConnectionApprovalCallback -= ApproveConnection;
        }

        /// <summary>Offline/LAN testing without Unity Relay or Lobby services.</summary>
        public void StartLocalHost()
        {
            RegisterPrefabs();
            UnityTransport utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (utp != null) utp.SetConnectionData(LocalHostIp, LocalPort);
            NetworkManager.Singleton.StartHost();
        }

        public void StartLocalClient()
        {
            RegisterPrefabs();
            UnityTransport utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (utp != null) utp.SetConnectionData(LocalHostIp, LocalPort);
            NetworkManager.Singleton.StartClient();
        }

        private void HandleServerStarted()
        {
            if (SessionStatePrefab == null)
            {
                Debug.LogError("[THE LAST HOUSE] SessionStatePrefab could not be created.");
                return;
            }
            GameObject go = Instantiate(SessionStatePrefab);
            NetworkObject no = go.GetComponent<NetworkObject>();
            if (no != null)
            {
                no.Spawn(false); // survives scene loads
                SessionState = go.GetComponent<GameSessionState>();
            }
            GameBootstrap boot = GameBootstrap.Instance;
            if (boot != null && boot.Session != null && SessionState != null)
            {
                SessionConfig s = boot.Session;
                SessionState.InitializeServer(s.RoomCode, s.GhostCount, (int)s.Difficulty, s.LevelSeed, s.ActiveGhosts);
            }
        }

        private void HandleClientStarted()
        {
            Debug.Log("[THE LAST HOUSE] Client connected to session.");
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (SessionState != null && NetworkManager.Singleton.IsServer)
            {
                SessionState.RegisterConnectedPlayer(clientId);
            }
            if (OnPlayerJoined != null) OnPlayerJoined(clientId);
        }

        private void HandleClientDisconnect(ulong clientId)
        {
            if (SessionState != null && NetworkManager.Singleton.IsServer)
            {
                SessionState.UnregisterConnectedPlayer(clientId);
            }
            if (OnPlayerLeft != null) OnPlayerLeft(clientId);
        }
    }
}
