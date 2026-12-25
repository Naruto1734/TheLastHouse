using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using TheLastHouse.Core;
using TheLastHouse.Data;

namespace TheLastHouse.Network
{
    /// <summary>
    /// Creates and joins private 5-player rooms using Unity Lobby 1.1 + Unity Relay 1.0.5.
    /// The 6-character LobbyCode is the private room code; the Relay join code is stored in
    /// member-only lobby data. Also exposes a direct-IP / localhost path for offline PC testing.
    /// </summary>
    public class RoomSessionManager : MonoBehaviour
    {
        public static RoomSessionManager Instance;

        public string LastError { get; private set; }
        public string ActiveLobbyId { get; private set; }
        public bool IsRelayRoom { get; private set; }

        private const string RelayDataKey = "tlh_relay";
        private const string ConnectionType = "dtls";
        private float heartbeatTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (string.IsNullOrEmpty(ActiveLobbyId)) return;
            heartbeatTimer += Time.deltaTime;
            if (heartbeatTimer < 25f) return;
            heartbeatTimer = 0f;
            try
            {
                LobbyService.Instance.SendHeartbeatPingAsync(ActiveLobbyId);
            }
            catch (Exception) { }
        }

        /// <summary>Host: allocate Relay, create a private Unity Lobby, start NGO host.</summary>
        public void CreatePrivateRoom(Action<string> roomCode, Action<string> onError)
        {
            LastError = "";
            GameBootstrap boot = GameBootstrap.Instance;
            if (boot == null) { Fail(onError, "GameBootstrap missing in MainMenu scene."); return; }

            SessionConfig s = boot.Session;
            s.IsHost = true;
            GameNetworkManager net = GameNetworkManager.Instance;
            if (net == null) { Fail(onError, "GameNetworkManager missing."); return; }

            // Offline / LAN development path when Unity Services are not configured.
            if (!boot.ServicesInitialized)
            {
                IsRelayRoom = false;
                s.RoomCode = GameConfig.GenerateRoomCode();
                net.StartLocalHost();
                if (roomCode != null) roomCode(s.RoomCode);
                return;
            }

            RunHostFlow(s, roomCode, onError);
        }

        private async void RunHostFlow(SessionConfig s, Action<string> roomCode, Action<string> onError)
        {
            try
            {
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(GameConfig.MaxConnections);
                if (allocation == null) { Fail(onError, "Relay allocation failed. Check Unity Dashboard."); return; }
                string relayJoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                CreateLobbyOptions opts = new CreateLobbyOptions();
                opts.IsPrivate = true;
                opts.Data = new Dictionary<string, DataObject>();
                opts.Data[RelayDataKey] = new DataObject(DataObject.VisibilityOptions.Member, relayJoinCode);
                Lobby lobby = await LobbyService.Instance.CreateLobbyAsync("THE LAST HOUSE", GameConfig.MaxPlayers, opts);

                ActiveLobbyId = lobby.Id;
                s.RoomCode = lobby.LobbyCode;

                UnityTransport utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
                if (utp == null) { Fail(onError, "UnityTransport missing on NetworkManager."); return; }
                ApplyHostRelay(utp, allocation, relayJoinCode);
                NetworkManager.Singleton.StartHost();
                IsRelayRoom = true;
                if (roomCode != null) roomCode(s.RoomCode);
            }
            catch (Exception e)
            {
                Fail(onError, "Create room error: " + e.Message);
            }
        }

        /// <summary>Client: enter the 6-character private room code and connect to the host.</summary>
        public void JoinPrivateRoom(string code, Action onJoined, Action<string> onError)
        {
            LastError = "";
            string clean = (code ?? "").Trim().ToUpperInvariant();
            if (clean.Length != GameConfig.RoomCodeLength)
            {
                Fail(onError, "Enter the 6-character room code.");
                return;
            }
            GameBootstrap boot = GameBootstrap.Instance;
            GameNetworkManager net = GameNetworkManager.Instance;
            if (boot == null || net == null) { Fail(onError, "Bootstrap or NetworkManager missing."); return; }
            boot.Session.IsHost = false;
            boot.Session.RoomCode = clean;

            if (!boot.ServicesInitialized)
            {
                IsRelayRoom = false;
                net.StartLocalClient();
                if (onJoined != null) onJoined();
                return;
            }

            RunClientFlow(clean, onJoined, onError);
        }

        private async void RunClientFlow(string roomCode, Action onJoined, Action<string> onError)
        {
            try
            {
                Lobby lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(roomCode);
                ActiveLobbyId = lobby.Id;
                if (lobby.Data == null || !lobby.Data.ContainsKey(RelayDataKey))
                {
                    Fail(onError, "Room has no active Relay allocation.");
                    return;
                }
                string relayJoinCode = lobby.Data[RelayDataKey].Value;
                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayJoinCode);

                UnityTransport utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
                if (utp == null) { Fail(onError, "UnityTransport missing on NetworkManager."); return; }
                ApplyClientRelay(utp, joinAllocation, relayJoinCode);
                NetworkManager.Singleton.StartClient();
                IsRelayRoom = true;
                if (onJoined != null) onJoined();
            }
            catch (Exception e)
            {
                Fail(onError, "Join room error: " + e.Message);
            }
        }

        private static void ApplyHostRelay(UnityTransport utp, Allocation allocation, string relayJoinCode)
        {
            string host;
            int port;
            bool secure;
            ResolveEndpoint(allocation.ServerEndpoints, allocation.RelayServer, out host, out port, out secure);
            utp.SetRelayServerData(host, (ushort)port, allocation.AllocationIdBytes,
                allocation.Key, allocation.ConnectionData, null, secure);
        }

        private static void ApplyClientRelay(UnityTransport utp, JoinAllocation allocation, string relayJoinCode)
        {
            string host;
            int port;
            bool secure;
            ResolveEndpoint(allocation.ServerEndpoints, null, out host, out port, out secure);
            utp.SetRelayServerData(host, (ushort)port, allocation.AllocationIdBytes,
                allocation.Key, allocation.ConnectionData, allocation.HostConnectionData, secure);
        }

        private static void ResolveEndpoint(List<RelayServerEndpoint> endpoints, RelayServer legacyServer, out string host, out int port, out bool secure)
        {
            if (endpoints != null && endpoints.Count > 0)
            {
                RelayServerEndpoint chosen = null;
                for (int i = 0; i < endpoints.Count; i++)
                {
                    if (endpoints[i] != null && endpoints[i].ConnectionType == ConnectionType)
                    {
                        chosen = endpoints[i];
                        break;
                    }
                }
                if (chosen == null) chosen = endpoints[0];
                host = chosen.Host;
                port = chosen.Port;
                secure = chosen.ConnectionType == "dtls" || chosen.ConnectionType == "wss" || chosen.Secure;
                return;
            }
            // 1.0.5 fallback to deprecated RelayServer field
            host = legacyServer != null ? legacyServer.IpV4 : "";
            port = legacyServer != null ? legacyServer.Port : 0;
            secure = true;
        }

        public void LeaveRoom()
        {
            string lobbyId = ActiveLobbyId;
            ActiveLobbyId = "";
            if (!string.IsNullOrEmpty(lobbyId))
            {
                try
                {
                    GameBootstrap boot = GameBootstrap.Instance;
                    if (boot != null && boot.Session.IsHost)
                    {
                        LobbyService.Instance.DeleteLobbyAsync(lobbyId);
                    }
                    else
                    {
                        LobbyService.Instance.RemovePlayerAsync(lobbyId, AuthenticationService.Instance.PlayerId);
                    }
                }
                catch (Exception) { }
            }
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

        private void Fail(Action<string> onError, string message)
        {
            LastError = message;
            Debug.LogWarning("[THE LAST HOUSE] " + message);
            if (onError != null) onError(message);
        }
    }
}
