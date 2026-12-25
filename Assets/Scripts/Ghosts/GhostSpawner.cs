using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using TheLastHouse.Data;
using TheLastHouse.Network;
using TheLastHouse.World;

namespace TheLastHouse.Ghosts
{
    /// <summary>
    /// Host-only spawner that instantiates the host-selected 1-5 unique ghosts into the
    /// generated 3D world, assigns their replicated identity, patrol route and difficulty scaling.
    /// </summary>
    [DisallowMultipleComponent]
    public class GhostSpawner : MonoBehaviour
    {
        [Header("Prefab")]
        public GameObject GhostPrefab;

        [Header("Spawn Delay")]
        public float StartDelay = 2.5f;

        public readonly List<GhostController> ActiveGhosts = new List<GhostController>();

        private LevelBuilder level;
        private GameSessionState session;
        private float elapsed;
        private bool spawned;
        private bool prefabResolved;

        private void Start()
        {
            level = FindFirstObjectByType<LevelBuilder>();
            session = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
            if (GhostPrefab == null && GameNetworkManager.Instance != null)
            {
                GhostPrefab = GameNetworkManager.Instance.GhostPrefab;
            }
            prefabResolved = GhostPrefab != null;
        }

        private void Update()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || spawned) return;
            elapsed += Time.deltaTime;
            if (elapsed < StartDelay) return;
            if (level == null) level = FindFirstObjectByType<LevelBuilder>();
            if (session == null && GameNetworkManager.Instance != null) session = GameNetworkManager.Instance.SessionState;
            if (level == null || session == null) return;
            if (!prefabResolved)
            {
                if (GameNetworkManager.Instance != null && GameNetworkManager.Instance.GhostPrefab != null)
                {
                    GhostPrefab = GameNetworkManager.Instance.GhostPrefab;
                    prefabResolved = true;
                }
                else
                {
                    Debug.LogError("[THE LAST HOUSE] GhostSpawner has no GhostPrefab assigned.");
                    spawned = true;
                    return;
                }
            }
            SpawnGhosts();
            spawned = true;
        }

        private void SpawnGhosts()
        {
            ActiveGhosts.Clear();
            GhostDefinition[] library = Resources.LoadAll<GhostDefinition>("Data/Ghosts");
            if (library == null || library.Length == 0) library = GhostDefinition.CreateDefaults();
            int count = Mathf.Clamp(session.GhostCount.Value, GameConfig.MinGhosts, GameConfig.MaxGhosts);
            float difficulty = GameConfig.DifficultyMultiplier((Difficulty)session.Difficulty.Value);
            List<string> names = new List<string>();

            for (int i = 0; i < count; i++)
            {
                GhostType type = (GhostType)i;
                if (!session.IsGhostActive(type)) continue;
                GhostDefinition def = GhostDefinition.Find(type, library);

                Vector3 spawnPos = level.GhostSpawnPoints.Count > i
                    ? level.GhostSpawnPoints[i % level.GhostSpawnPoints.Count].position
                    : new Vector3(-6f, 0.2f, -6f + i * 2f);
                UnityEngine.AI.NavMeshHit hit;
                if (UnityEngine.AI.NavMesh.SamplePosition(spawnPos, out hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) spawnPos = hit.position;

                GameObject ghost = Instantiate(GhostPrefab, spawnPos, Quaternion.identity);
                NetworkObject no = ghost.GetComponent<NetworkObject>();
                if (no != null) no.Spawn(true);

                // Configure after spawning so GhostTypeValue replicates to every client and
                // OnValueChanged rebuilds the correct silhouette on the client rig.
                GhostController ai = ghost.GetComponent<GhostController>();
                if (ai != null)
                {
                    ai.Configure(def, level.PatrolPoints, difficulty);
                    if (ai.GhostTypeValue.Value != (int)def.Type) ai.GhostTypeValue.Value = (int)def.Type;
                    ActiveGhosts.Add(ai);
                }
                GhostVisuals visuals = ghost.GetComponent<GhostVisuals>();
                if (visuals != null) visuals.ApplyDefinition(def);
                names.Add(def.DisplayName);
            }

            string message = names.Count > 0
                ? "THE HOUSE IS HAUNTED BY: " + string.Join(", ", names.ToArray())
                : "THE HOUSE IS QUIET... FOR NOW.";
            session.BroadcastToast(message);
            TheLastHouse.Core.GameEvents.Toast(message);
        }
    }
}
