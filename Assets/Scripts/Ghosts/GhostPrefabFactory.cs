using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using Unity.Netcode.Components;
using TheLastHouse.Ghosts;

namespace TheLastHouse.Ghosts
{
    /// <summary>
    /// Creates and registers a valid NGO ghost prefab at runtime when the user has not
    /// assigned one in the Inspector. This guarantees the 5 ghost prefabs work out of the box
    /// without manual prefab authoring, while still allowing a custom Blender/Animator prefab
    /// to be assigned on GameNetworkManager.GhostPrefab.
    /// Call before NetworkManager.StartHost() / StartClient().
    /// </summary>
    public static class GhostPrefabFactory
    {
        public static GameObject CreateAndRegister(NetworkManager nm)
        {
            GameObject go = Create();
            if (go == null || nm == null) return go;
            nm.AddNetworkPrefab(go);
            return go;
        }

        /// <summary>Builds the ghost rig without registering it (used by Editor prefab authoring).</summary>
        public static GameObject Create()
        {
            GameObject go = new GameObject("GhostPrefab_Runtime");
            go.layer = 9; // Ghosts layer (ignored by player raycasts and ghost sight)

            NetworkObject netObj = go.AddComponent<NetworkObject>();
            netObj.DestroyWithScene = true;

            NetworkTransform netTransform = go.AddComponent<NetworkTransform>();
            if (netTransform == null) return null;
            netTransform.SyncPositionX = true;
            netTransform.SyncPositionY = true;
            netTransform.SyncPositionZ = true;
            netTransform.SyncRotAngleX = false;
            netTransform.SyncRotAngleY = true;
            netTransform.SyncRotAngleZ = false;
            netTransform.SyncScaleX = false;
            netTransform.SyncScaleY = false;
            netTransform.SyncScaleZ = false;

            NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.36f;
            agent.height = 1.85f;
            agent.speed = 2.5f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            go.AddComponent<GhostController>();
            go.AddComponent<GhostVisuals>();
            // NGO 2.14 excludes inactive NetworkBehaviours from spawn/synchronization.
            go.SetActive(true);
            return go;
        }
    }
}
