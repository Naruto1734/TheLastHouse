using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using TheLastHouse.Audio;
using TheLastHouse.Core;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.Player
{
    /// <summary>
    /// Builds and registers a complete first-person player NetworkObject prefab at runtime
    /// when GameNetworkManager.PlayerPrefab is not assigned in the Inspector.
    /// Includes CharacterController, camera, flashlight, interaction raycast, replicated
    /// vitals, mobile input and global voice chat.
    /// </summary>
    public static class PlayerPrefabFactory
    {
        public static GameObject CreateAndRegister(NetworkManager nm)
        {
            GameObject root = Create();
            if (root == null || nm == null) return root;
            nm.AddNetworkPrefab(root);
            return root;
        }

        /// <summary>Builds the player rig without registering it (used by Editor prefab authoring).</summary>
        public static GameObject Create()
        {
            GameObject root = new GameObject("PlayerPrefab_Runtime");
            root.AddComponent<NetworkObject>();

            NetworkTransform netTransform = root.AddComponent<NetworkTransform>();
            netTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            netTransform.SyncPositionX = true;
            netTransform.SyncPositionY = true;
            netTransform.SyncPositionZ = true;
            netTransform.SyncRotAngleX = false;
            netTransform.SyncRotAngleY = true;
            netTransform.SyncRotAngleZ = false;
            netTransform.SyncScaleX = false;
            netTransform.SyncScaleY = false;
            netTransform.SyncScaleZ = false;

            root.AddComponent<CharacterController>();
            root.AddComponent<PlayerNetworkState>();
            root.AddComponent<FirstPersonController>();
            root.AddComponent<FlashlightController>();
            root.AddComponent<AudioSource>();
            root.AddComponent<GlobalVoiceChat>();

            // Camera pivot + first-person camera (tagged MainCamera for AudioManager / JumpscareEffect)
            GameObject pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.58f, 0f);

            GameObject camGo = new GameObject("FirstPersonCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.07f;
            cam.farClipPlane = 65f;
            cam.enabled = false; // FirstPersonController enables only the local owner camera
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PlayerInteractor>();

            GameObject lightGo = new GameObject("FlashlightSpot");
            lightGo.transform.SetParent(pivot.transform, false);
            lightGo.transform.localPosition = new Vector3(0.18f, -0.12f, 0.1f);
            Light spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 21f;
            spot.spotAngle = 42f;
            spot.intensity = 0f;
            spot.shadows = LightShadows.None;

            FlashlightController flashlight = root.GetComponent<FlashlightController>();
            if (flashlight != null) flashlight.SpotLight = spot;

            FirstPersonController fp = root.GetComponent<FirstPersonController>();
            if (fp != null)
            {
                fp.CameraPivot = pivot.transform;
                fp.PlayerCamera = cam;
            }

            // NGO 2.14 excludes inactive NetworkBehaviours from spawn/synchronization.
            root.SetActive(true);
            return root;
        }
    }
}
