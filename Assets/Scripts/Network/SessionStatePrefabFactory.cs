using UnityEngine;
using Unity.Netcode;

namespace TheLastHouse.Network
{
    /// <summary>
    /// Runtime-registered fallback SessionState NetworkObject prefab so the host can spawn
    /// authoritative match state without requiring manual prefab authoring.
    /// </summary>
    public static class SessionStatePrefabFactory
    {
        public static GameObject CreateAndRegister(NetworkManager nm)
        {
            GameObject go = Create();
            if (go == null || nm == null) return go;
            nm.AddNetworkPrefab(go);
            return go;
        }

        /// <summary>Builds the session-state object without registering it (used by Editor prefab authoring).</summary>
        public static GameObject Create()
        {
            GameObject go = new GameObject("GameSessionStatePrefab_Runtime");
            go.AddComponent<NetworkObject>();
            go.AddComponent<GameSessionState>();
            // NGO 2.14 excludes inactive NetworkBehaviours from spawn/synchronization.
            go.SetActive(true);
            return go;
        }
    }
}
