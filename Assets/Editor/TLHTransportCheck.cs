using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using TheLastHouse.Network;

namespace TheLastHouse.EditorTools
{
    /// <summary>
    /// Batch-mode host + client transport check for THE LAST HOUSE.
    /// Enters play mode on 04_Gameplay, starts a local host, then a local client, and
    /// verifies NetworkConfig.NetworkTransport is bound on both paths.
    /// Batch: -batchmode -nographics -projectPath C:\TLH
    ///        -executeMethod TheLastHouse.EditorTools.TLHTransportCheck.RunHostClientCheck
    /// </summary>
    [InitializeOnLoad]
    public static class TLHTransportCheck
    {
        private const string PendingKey = "TLH_TransportCheck_Pending";
        private const string ScenePath = "Assets/Scenes/04_Gameplay.unity";
        private const double TimeoutSeconds = 45.0;

        private static bool active;
        private static int phase;
        private static double phaseStart;
        private static double runStart;

        static TLHTransportCheck()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += OnUpdate;
        }

        public static void RunHostClientCheck()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(PendingKey, true);
            Debug.Log("[TLH TRANSPORT CHECK] Entering play mode on " + ScenePath);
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
            Debug.Log("[TLH TRANSPORT CHECK] Play mode entered.");
        }

        private static void Fail(string reason)
        {
            active = false;
            Debug.LogError("[TLH TRANSPORT CHECK] FAILED: " + reason);
            EditorApplication.Exit(1);
        }

        private static bool AssertTransport(out NetworkManager nm, out GameNetworkManager gameNet)
        {
            nm = NetworkManager.Singleton;
            gameNet = GameNetworkManager.Instance;
            if (nm == null) { Fail("NetworkManager.Singleton is null."); return false; }
            if (gameNet == null) { Fail("GameNetworkManager.Instance is null."); return false; }
            if (nm.NetworkConfig == null) { Fail("NetworkConfig is null."); return false; }
            if (nm.NetworkConfig.NetworkTransport == null)
            {
                Fail("NetworkConfig.NetworkTransport is null.");
                return false;
            }
            return true;
        }

        private static void OnUpdate()
        {
            if (!active) return;
            double now = EditorApplication.timeSinceStartup;
            if (now - runStart > TimeoutSeconds)
            {
                Fail("Timed out in phase " + phase);
                return;
            }
            if (now - phaseStart < 0.4) return;

            NetworkManager nm;
            GameNetworkManager gameNet;
            if (phase == 0)
            {
                if (!AssertTransport(out nm, out gameNet)) return;
                Debug.Log("[TLH TRANSPORT CHECK] Transport bound: " +
                    nm.NetworkConfig.NetworkTransport.GetType().Name + " (UnityTransport=" +
                    (nm.GetComponent<UnityTransport>() != null) + ")");
                gameNet.StartLocalHost();
                Debug.Log("[TLH TRANSPORT CHECK] StartLocalHost called; IsServer=" + nm.IsServer);
                phase = 1;
                phaseStart = now;
            }
            else if (phase == 1)
            {
                if (!AssertTransport(out nm, out gameNet)) return;
                Debug.Log("[TLH TRANSPORT CHECK] Host running: IsServer=" + nm.IsServer +
                    ", IsHost=" + nm.IsHost + ", Transport=" + nm.NetworkConfig.NetworkTransport.GetType().Name);
                nm.Shutdown();
                phase = 2;
                phaseStart = now;
            }
            else if (phase == 2)
            {
                if (!AssertTransport(out nm, out gameNet)) return;
                gameNet.StartLocalClient();
                Debug.Log("[TLH TRANSPORT CHECK] StartLocalClient called; IsClient=" + nm.IsClient);
                phase = 3;
                phaseStart = now;
            }
            else
            {
                if (!AssertTransport(out nm, out gameNet)) return;
                Debug.Log("[TLH TRANSPORT CHECK] Client path running: IsClient=" + nm.IsClient +
                    ", Transport=" + nm.NetworkConfig.NetworkTransport.GetType().Name);
                nm.Shutdown();
                active = false;
                Debug.Log("[TLH TRANSPORT CHECK] COMPLETE: host + client startup, transport assigned on both paths.");
                EditorApplication.Exit(0);
            }
        }
    }
}
