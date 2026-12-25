using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using TheLastHouse.Core;
using TheLastHouse.Data;
using TheLastHouse.Ghosts;
using TheLastHouse.Network;
using TheLastHouse.World;

namespace TheLastHouse.EditorTools
{
    /// <summary>
    /// Batch play-mode verification for THE LAST HOUSE:
    /// 5-player connection approval (6th rejected), mid-match DoorOpenMask (0-49, locked 1-3)
    /// late-joiner serialization sync, GhostSpawner state, and 01_MainMenu -> 05_Results
    /// scene transitions with single AudioListener / valid NetworkTransport at every step.
    /// Batch: -batchmode -nographics -projectPath C:\TLH
    ///        -executeMethod TheLastHouse.EditorTools.TLHPlayModeCheck.Run
    /// </summary>
    [InitializeOnLoad]
    public static class TLHPlayModeCheck
    {
        private const string PendingKey = "TLH_PlayModeCheck_Pending";
        private const string ScenePath = "Assets/Scenes/04_Gameplay.unity";
        private const double TimeoutSeconds = 120.0;

        private static bool active;
        private static int phase;
        private static double phaseStart;
        private static double runStart;
        private static int failCount;
        private static int sceneIndex;
        private static readonly string[] TransitionScenes =
        {
            "01_MainMenu", "02_Lobby", "03_GhostSelection", "04_Gameplay", "05_Results"
        };

        static TLHPlayModeCheck()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += OnUpdate;
        }

        public static void Run()
        {
            failCount = 0;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(PendingKey, true);
            Debug.Log("[TLH PLAYMODE CHECK] Entering play mode on " + ScenePath);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            if (!SessionState.GetBool(PendingKey, false)) return;
            SessionState.SetBool(PendingKey, false);
            runStart = EditorApplication.timeSinceStartup;
            phaseStart = runStart;
            phase = 0;
            active = true;
            Debug.Log("[TLH PLAYMODE CHECK] Play mode entered.");
        }

        private static void Fail(string reason)
        {
            failCount++;
            active = false;
            Debug.LogError("[TLH PLAYMODE CHECK] FAIL: " + reason);
            EditorApplication.Exit(1);
        }

        private static void Pass(string message)
        {
            Debug.Log("[TLH PLAYMODE CHECK] PASS: " + message);
        }

        private static List<NetworkClient> ConnectedClientsList(NetworkManager nm)
        {
            FieldInfo cmField = typeof(NetworkManager).GetField("ConnectionManager",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (cmField == null) throw new Exception("NetworkManager.ConnectionManager not found.");
            object cm = cmField.GetValue(nm);
            FieldInfo listField = cm.GetType().GetField("ConnectedClientsList",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (listField == null) throw new Exception("ConnectedClientsList field not found.");
            return (List<NetworkClient>)listField.GetValue(cm);
        }

        private static bool AssertCore(out NetworkManager nm, out GameNetworkManager gameNet)
        {
            nm = NetworkManager.Singleton;
            gameNet = GameNetworkManager.Instance;
            if (nm == null) { Fail("NetworkManager.Singleton is null."); return false; }
            if (gameNet == null) { Fail("GameNetworkManager.Instance is null."); return false; }
            if (nm.NetworkConfig == null || nm.NetworkConfig.NetworkTransport == null)
            {
                Fail("NetworkConfig.NetworkTransport is null.");
                return false;
            }
            return true;
        }

        private static void CheckConnectionApproval(NetworkManager nm)
        {
            if (!nm.NetworkConfig.ConnectionApproval)
                throw new Exception("NetworkConfig.ConnectionApproval is false.");
            Action<NetworkManager.ConnectionApprovalRequest, NetworkManager.ConnectionApprovalResponse> cb =
                nm.ConnectionApprovalCallback;
            if (cb == null) throw new Exception("ConnectionApprovalCallback is null.");

            List<NetworkClient> clients = ConnectedClientsList(nm);
            int initial = clients.Count;
            Debug.Log("[TLH PLAYMODE CHECK] Initial connected clients (host): " + initial);

            for (int before = initial; before < GameConfig.MaxPlayers; before++)
            {
                var req = new NetworkManager.ConnectionApprovalRequest
                {
                    ClientNetworkId = (ulong)(100 + before)
                };
                var resp = new NetworkManager.ConnectionApprovalResponse();
                cb(req, resp);
                if (!resp.Approved || !resp.CreatePlayerObject || resp.Pending)
                    throw new Exception("Player #" + (before + 1) + " rejected: Approved=" + resp.Approved +
                        ", CreatePlayerObject=" + resp.CreatePlayerObject + ", Pending=" + resp.Pending +
                        ", Reason=" + resp.Reason);
                Debug.Log("[TLH PLAYMODE CHECK] Player #" + (before + 1) + " approved (count before=" + before + ").");
                clients.Add(new NetworkClient { ClientId = req.ClientNetworkId });
            }

            if (clients.Count != GameConfig.MaxPlayers)
                throw new Exception("Expected 5 connected clients, got " + clients.Count + ".");

            var sixth = new NetworkManager.ConnectionApprovalRequest { ClientNetworkId = 999UL };
            var sixthResp = new NetworkManager.ConnectionApprovalResponse();
            cb(sixth, sixthResp);
            if (sixthResp.Approved || sixthResp.CreatePlayerObject || sixthResp.Pending ||
                string.IsNullOrEmpty(sixthResp.Reason) || !sixthResp.Reason.Contains("5 players maximum"))
                throw new Exception("6th connection not rejected as expected: Approved=" + sixthResp.Approved +
                    ", CreatePlayerObject=" + sixthResp.CreatePlayerObject + ", Reason=" + sixthResp.Reason);
            Debug.Log("[TLH PLAYMODE CHECK] Player #6 rejected: " + sixthResp.Reason);

            while (clients.Count > initial) clients.RemoveAt(clients.Count - 1);
            Pass("5-player connection approval (accepted players 1-5, rejected 6th).");
        }

        private static void CheckDoorMaskAndLateJoiner(WorldStateNetwork world, GameSessionState session)
        {
            if (world == null || !world.GetComponent<NetworkObject>().IsSpawned)
                throw new Exception("WorldStateNetwork not spawned.");

            if (world.DoorOpenMask.ReadPerm != NetworkVariableReadPermission.Everyone ||
                world.DoorOpenMask.WritePerm != NetworkVariableWritePermission.Server)
                throw new Exception("DoorOpenMask permissions are not Everyone-read / Server-write.");

            ulong mask = 0UL;
            for (int id = 0; id < 50; id++)
                if ((id % 2 == 0) || (id >= WorldStateNetwork.FirstLockedDoorId && id <= WorldStateNetwork.LastLockedDoorId))
                    mask |= (1UL << id);

            world.DoorOpenMask.Value = mask;
            if (world.DoorOpenMask.Value != mask)
                throw new Exception("Server DoorOpenMask write failed.");
            if ((world.DoorOpenMask.Value >> 50) != 0UL)
                throw new Exception("Unexpected bits above door ID 49.");

            for (int id = 0; id < 50; id++)
            {
                bool expected = (mask & (1UL << id)) != 0UL;
                if (world.IsDoorOpen(id) != expected)
                    throw new Exception("IsDoorOpen mismatch at door ID " + id + ".");
            }

            // Exercise the exact NGO NetworkVariable serialization path used for late-joiner spawn sync.
            byte[] payload;
            using (FastBufferWriter writer = new FastBufferWriter(128, Allocator.Temp))
            {
                world.DoorOpenMask.WriteField(writer);
                payload = writer.ToArray();
            }
            using (FastBufferReader reader = new FastBufferReader(new ArraySegment<byte>(payload), Allocator.Temp))
            {
                NetworkVariable<ulong> clientCopy = new NetworkVariable<ulong>();
                clientCopy.ReadField(reader);
                if (clientCopy.Value != mask)
                    throw new Exception("Late-joiner DoorOpenMask serialization mismatch: got " +
                        clientCopy.Value + ", expected " + mask + ".");
            }

            InteractableDoor[] doors = UnityEngine.Object.FindObjectsByType<InteractableDoor>(FindObjectsSortMode.None);
            bool[] seen = new bool[50];
            int lockedCount = 0;
            for (int i = 0; i < doors.Length; i++)
            {
                int id = doors[i].DoorId;
                if (id < 0 || id >= 50 || seen[id])
                    throw new Exception("Duplicate or out-of-range InteractableDoor.DoorId: " + id);
                seen[id] = true;
                bool expectedLocked = (id >= WorldStateNetwork.FirstLockedDoorId &&
                    id <= WorldStateNetwork.LastLockedDoorId);
                if (doors[i].IsLocked != expectedLocked)
                    throw new Exception("IsLocked mismatch at door ID " + id + ".");
                if (doors[i].IsLocked) lockedCount++;
            }
            for (int id = 0; id < 50; id++)
                if (!seen[id]) throw new Exception("Missing InteractableDoor for ID " + id + ".");
            if (lockedCount != 3) throw new Exception("Expected 3 locked doors, got " + lockedCount + ".");
            if (WorldStateNetwork.RequiredKeysForDoor(1) != 1 ||
                WorldStateNetwork.RequiredKeysForDoor(2) != 2 ||
                WorldStateNetwork.RequiredKeysForDoor(3) != 2)
                throw new Exception("RequiredKeysForDoor mismatch for locked doors 1-3.");

            // Server-side locked-door key enforcement (no keys -> reject, 1 key -> door 1, 2 keys -> doors 2-3).
            session.KeysFound.Value = 0;
            bool before1 = world.IsDoorOpen(1);
            world.RequestToggleDoorServerRpc(1, false);
            if (world.IsDoorOpen(1) != before1)
                throw new Exception("Locked door 1 toggled without a key.");
            session.KeysFound.Value = 1;
            world.RequestToggleDoorServerRpc(1, true);
            if (world.IsDoorOpen(1) == before1)
                throw new Exception("Locked door 1 did not toggle with 1 key.");
            session.KeysFound.Value = 2;
            bool before2 = world.IsDoorOpen(2);
            world.RequestToggleDoorServerRpc(2, true);
            if (world.IsDoorOpen(2) == before2)
                throw new Exception("Locked door 2 did not toggle with 2 keys.");

            Pass("DoorOpenMask 0-49 replication + late-joiner serialization sync + locked doors 1-3 key enforcement.");
        }

        private static void CheckGhostSpawner()
        {
            GhostSpawner spawner = UnityEngine.Object.FindFirstObjectByType<GhostSpawner>();
            if (spawner == null) throw new Exception("GhostSpawner not found in 04_Gameplay.");
            FieldInfo spawnedField = typeof(GhostSpawner).GetField("spawned",
                BindingFlags.Instance | BindingFlags.NonPublic);
            bool spawned = spawnedField != null && (bool)spawnedField.GetValue(spawner);
            if (!spawned) throw new Exception("GhostSpawner has not completed spawning.");
            if (spawner.ActiveGhosts.Count < 1)
                throw new Exception("GhostSpawner.ActiveGhosts is empty.");

            HashSet<int> types = new HashSet<int>();
            for (int i = 0; i < spawner.ActiveGhosts.Count; i++)
            {
                GhostController ghost = spawner.ActiveGhosts[i];
                NetworkObject no = ghost.GetComponent<NetworkObject>();
                if (no == null || !no.IsSpawned)
                    throw new Exception("Ghost #" + i + " NetworkObject is not spawned.");
                if (!ghost.enabled)
                    throw new Exception("Ghost #" + i + " AI is not enabled on host.");
                NetworkTransform nt = ghost.GetComponent<NetworkTransform>();
                if (nt == null || nt.AuthorityMode != NetworkTransform.AuthorityModes.Server)
                    throw new Exception("Ghost #" + i + " NetworkTransform is not server-authoritative.");
                types.Add(ghost.GhostTypeValue.Value);
                Debug.Log("[TLH PLAYMODE CHECK] Ghost #" + i + ": type=" + ghost.GhostTypeValue.Value +
                    ", state=" + ghost.StateValue.Value + ", spawned=" + no.IsSpawned);
            }
            Pass("GhostSpawner active: " + spawner.ActiveGhosts.Count + " server-authoritative ghosts, " +
                types.Count + " unique replicated types.");
        }

        private static void CheckScene(string name)
        {
            int listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;
            int managers = UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None).Length;
            if (listeners != 1)
                throw new Exception(name + ": expected 1 AudioListener, found " + listeners + ".");
            if (managers != 1)
                throw new Exception(name + ": expected 1 NetworkManager, found " + managers + ".");
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || nm.NetworkConfig == null || nm.NetworkConfig.NetworkTransport == null)
                throw new Exception(name + ": NetworkConfig.NetworkTransport is null.");
            if (GameBootstrap.Instance == null)
                throw new Exception(name + ": GameBootstrap.Instance is null.");
            Debug.Log("[TLH PLAYMODE CHECK] Scene " + name + ": AudioListener=" + listeners +
                ", NetworkManager=" + managers + ", Transport=" + nm.NetworkConfig.NetworkTransport.GetType().Name);
        }

        private static void OnUpdate()
        {
            if (!active) return;
            try
            {
                double now = EditorApplication.timeSinceStartup;
                if (now - runStart > TimeoutSeconds) { Fail("Timed out in phase " + phase); return; }

                NetworkManager nm;
                GameNetworkManager gameNet;
                if (phase == 0)
                {
                    if (now - phaseStart < 0.5) return;
                    if (!AssertCore(out nm, out gameNet)) return;
                    gameNet.StartLocalHost();
                    Debug.Log("[TLH PLAYMODE CHECK] StartLocalHost: IsServer=" + nm.IsServer +
                        ", Transport=" + nm.NetworkConfig.NetworkTransport.GetType().Name);
                    phase = 1;
                    phaseStart = now;
                }
                else if (phase == 1)
                {
                    if (now - phaseStart < 4.0) return;
                    if (!AssertCore(out nm, out gameNet)) return;
                    CheckConnectionApproval(nm);
                    phase = 2;
                    phaseStart = now;
                }
                else if (phase == 2)
                {
                    if (now - phaseStart < 1.0) return;
                    if (!AssertCore(out nm, out gameNet)) return;
                    WorldStateNetwork foundWorld = UnityEngine.Object.FindFirstObjectByType<WorldStateNetwork>();
                    if (WorldStateNetwork.Instance == null || GameNetworkManager.Instance.SessionState == null)
                        throw new Exception("WorldStateNetwork or GameSessionState missing mid-match: " +
                            "Instance=" + (WorldStateNetwork.Instance != null) +
                            ", FoundInScene=" + (foundWorld != null) +
                            ", SessionState=" + (GameNetworkManager.Instance.SessionState != null) +
                            ", net.WorldStatePrefab=" + (GameNetworkManager.Instance.WorldStatePrefab != null));
                    CheckDoorMaskAndLateJoiner(WorldStateNetwork.Instance, GameNetworkManager.Instance.SessionState);
                    phase = 3;
                    phaseStart = now;
                }
                else if (phase == 3)
                {
                    CheckGhostSpawner();
                    if (!AssertCore(out nm, out gameNet)) return;
                    nm.Shutdown();
                    sceneIndex = 0;
                    phase = 4;
                    phaseStart = now;
                }
                else if (phase == 4)
                {
                    if (now - phaseStart < 0.8) return;
                    GameBootstrap boot = GameBootstrap.Instance;
                    if (boot == null) throw new Exception("GameBootstrap.Instance is null.");
                    string target = TransitionScenes[sceneIndex];
                    if (target == "01_MainMenu") boot.LoadMainMenu();
                    else if (target == "02_Lobby") boot.LoadLobby();
                    else if (target == "03_GhostSelection") boot.LoadGhostSelection();
                    else if (target == "04_Gameplay") boot.LoadGameplay();
                    else if (target == "05_Results") boot.LoadResults();
                    CheckScene(target);
                    sceneIndex++;
                    if (sceneIndex >= TransitionScenes.Length)
                    {
                        Pass("Scene transitions 01_MainMenu -> 05_Results (single AudioListener, valid Transport).");
                        active = false;
                        Debug.Log("[TLH PLAYMODE CHECK] COMPLETE: all checks passed, failures=" + failCount);
                        EditorApplication.Exit(0);
                        return;
                    }
                    phaseStart = now;
                }
            }
            catch (Exception e)
            {
                Fail(e.ToString());
            }
        }
    }
}
