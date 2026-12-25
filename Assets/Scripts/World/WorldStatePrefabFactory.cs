using UnityEngine;
using Unity.Netcode;

namespace TheLastHouse.World
{
    /// <summary>
    /// Registers a runtime NetworkObject carrying WorldStateNetwork before the host starts,
    /// so door/pickup/puzzle/escape state replicates without manual prefab authoring.
    /// </summary>
    public static class WorldStatePrefabFactory
    {
        public static GameObject CreateAndRegister(NetworkManager nm)
        {
            GameObject go = Create();
            if (go == null || nm == null) return go;
            nm.AddNetworkPrefab(go);
            return go;
        }

        /// <summary>Builds the world-state object without registering it (used by Editor prefab authoring).</summary>
        public static GameObject Create()
        {
            GameObject go = new GameObject("WorldStateNetworkPrefab_Runtime");
            go.AddComponent<NetworkObject>();
            go.AddComponent<WorldStateNetwork>();
            // NGO 2.14 excludes inactive NetworkBehaviours from spawn/synchronization.
            go.SetActive(true);
            return go;
        }
    }
}
