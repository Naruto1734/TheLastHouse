using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using TheLastHouse.Audio;
using TheLastHouse.Core;
using TheLastHouse.Data;
using TheLastHouse.Ghosts;
using TheLastHouse.Network;
using TheLastHouse.Player;
using TheLastHouse.UI;
using TheLastHouse.World;

namespace TheLastHouse.Core
{
    /// <summary>
    /// Wires the 04_Gameplay scene at runtime: deterministic level build, world state
    /// replication, player spawn placement, local camera effects/HUD/audio, and results flow.
    /// Add this component to an empty "GameplayDirector" GameObject in 04_Gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameplayDirector : MonoBehaviour
    {
        [Header("Scene References (optional)")]
        public LevelBuilder Level;
        public GameObject WorldStatePrefab;
        public bool SpawnWorldStateOnServer = true;

        private readonly HashSet<ulong> placedPlayers = new HashSet<ulong>();
        private bool initialized;
        private float elapsed;
        private GameSessionState session;
        private WorldStateNetwork worldState;
        private bool resultsRequested;

        private void Start()
        {
            GameEvents.OnEscapeSuccess += OnMatchEnded;
            GameEvents.OnGameOver += OnMatchEnded;
        }

        private void OnDestroy()
        {
            GameEvents.OnEscapeSuccess -= OnMatchEnded;
            GameEvents.OnGameOver -= OnMatchEnded;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (!initialized && elapsed >= 0.35f) TryInitialize();
            if (!IsServerActive()) return;

            // Place each player at one of the 5 deterministic spawn points once.
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null) return;
            int slotIndex = 0;
            foreach (KeyValuePair<ulong, NetworkClient> pair in nm.ConnectedClients)
            {
                if (pair.Value.PlayerObject == null) continue;
                if (placedPlayers.Contains(pair.Key)) { slotIndex++; continue; }
                Vector3[] spawns = Level != null ? Level.PlayerSpawns : null;
                Vector3 pos = spawns != null && slotIndex < spawns.Length
                    ? spawns[slotIndex]
                    : new Vector3(-2f + slotIndex * 1.2f, 0.25f, 6f);
                pair.Value.PlayerObject.transform.position = pos;
                pair.Value.PlayerObject.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                placedPlayers.Add(pair.Key);
                slotIndex++;
            }

            if (session != null && session.Phase.Value == (int)GamePhase.Results) OnMatchEnded();
        }

        private bool IsServerActive()
        {
            return NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        }

        private void TryInitialize()
        {
            GameNetworkManager net = GameNetworkManager.Instance;
            if (net == null) return;
            session = net.SessionState;
            if (session == null) return;

            if (Level == null) Level = FindFirstObjectByType<LevelBuilder>();
            if (Level != null && (Level.GeneratedRoot == null || Level.Seed != session.LevelSeed.Value))
            {
                Level.Build(session.LevelSeed.Value);
            }

            if (IsServerActive() && SpawnWorldStateOnServer)
            {
                worldState = FindFirstObjectByType<WorldStateNetwork>();
                if (worldState == null)
                {
                    GameObject prefab = WorldStatePrefab != null ? WorldStatePrefab : net.WorldStatePrefab;
                    if (prefab == null)
                    {
                        Debug.LogError("[THE LAST HOUSE] WorldStatePrefab is missing.");
                        return;
                    }
                    GameObject go = Instantiate(prefab);
                    NetworkObject no = go.GetComponent<NetworkObject>();
                    if (no != null) no.Spawn(true);
                    worldState = go.GetComponent<WorldStateNetwork>();
                }
            }

            if (IsServerActive() && FindFirstObjectByType<GhostSpawner>() == null)
            {
                GameObject spawnerGo = new GameObject("GhostSpawner");
                GhostSpawner spawner = spawnerGo.AddComponent<GhostSpawner>();
                spawner.GhostPrefab = net.GhostPrefab;
            }
            // Local client visuals, audio and HUD
            ConfigureLocalPlayer();
            initialized = true;
        }

        private void ConfigureLocalPlayer()
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera cam = cameras[i];
                if (cam == null || cam.tag != "MainCamera") continue;
                // Prefer the local player's first-person camera over the scene placeholder camera.
                if (cam.GetComponent<PlayerInteractor>() == null && cam.GetComponentInParent<FirstPersonController>() == null)
                {
                    AudioListener placeholder = cam.GetComponent<AudioListener>();
                    if (placeholder != null) placeholder.enabled = false;
                    continue;
                }
                if (cam.GetComponent<JumpscareEffect>() == null) cam.gameObject.AddComponent<JumpscareEffect>();
                AudioManager am = AudioManager.Instance;
                if (am != null)
                {
                    am.CameraSource = cam.gameObject.GetComponent<AudioSource>();
                    if (am.CameraSource == null) am.CameraSource = cam.gameObject.AddComponent<AudioSource>();
                    am.CameraSource.spatialBlend = 0f;
                    am.StartAmbience();
                }
                break;
            }
            if (FindFirstObjectByType<HUDUI>() == null)
            {
                GameObject hud = new GameObject("HUDUI");
                hud.AddComponent<HUDUI>();
            }
            QualityController.Apply(QualityController.CurrentTier);
        }

        private void OnMatchEnded()
        {
            if (resultsRequested) return;
            resultsRequested = true;
            GameBootstrap boot = GameBootstrap.Instance;
            if (boot != null) boot.LoadResults();
        }
    }
}
