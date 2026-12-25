using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TheLastHouse.Core;
using TheLastHouse.Ghosts;
using TheLastHouse.Network;
using TheLastHouse.Player;
using TheLastHouse.UI;
using TheLastHouse.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace TheLastHouse.EditorTools
{
    /// <summary>
    /// One-click project setup and CI entry points for THE LAST HOUSE.
    /// Creates URP assets tuned for a Ryzen 7 3700U / Vega 10 / 8 GB laptop,
    /// configures Android (API 31+, IL2CPP, ARM64), creates the 5 scenes,
    /// and builds Android / Windows player binaries in batch mode.
    ///
    /// Menu: THE LAST HOUSE > Setup Project (URP, Settings, Scenes)
    /// Batch: -executeMethod TheLastHouse.EditorTools.TLHProjectSetup.SetupAll
    ///        -executeMethod TheLastHouse.EditorTools.TLHProjectSetup.BuildAndroid
    /// </summary>
    public static class TLHProjectSetup
    {
        private const string SettingsDir = "Assets/Settings";
        private const string ScenesDir = "Assets/Scenes";
        private const string UrpLow = SettingsDir + "/TLH_URP_Low.asset";
        private const string UrpMedium = SettingsDir + "/TLH_URP_Medium.asset";
        private const string UrpHigh = SettingsDir + "/TLH_URP_High.asset";
        private const string UrpRenderer = SettingsDir + "/TLH_URP_Renderer.asset";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string PlayerPrefabPath = PrefabsDir + "/PlayerPrefab.prefab";
        private const string GhostPrefabPath = PrefabsDir + "/GhostPrefab.prefab";
        private const string WorldStatePrefabPath = PrefabsDir + "/WorldStatePrefab.prefab";
        private const string SessionStatePrefabPath = PrefabsDir + "/SessionStatePrefab.prefab";

        [MenuItem("THE LAST HOUSE/Setup Project (URP, Settings, Scenes)")]
        public static void SetupAll()
        {
            EnsureFolder(SettingsDir);
            EnsureFolder(ScenesDir);
            EnsureFolder(PrefabsDir);
            SetupURP();
            SetupPlayerSettings();
            CreateNetworkPrefabs();
            CreateScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TLH SETUP] Project setup complete.");
        }

        private static GameObject SaveTempPrefab(GameObject temp, string path)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            // NGO 2.14 excludes inactive root NetworkBehaviours from spawning and synchronization.
            temp.SetActive(true);
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(temp, path);
            UnityEngine.Object.DestroyImmediate(temp);
            return asset;
        }

        public static void CreateNetworkPrefabs()
        {
            SaveTempPrefab(PlayerPrefabFactory.Create(), PlayerPrefabPath);
            SaveTempPrefab(GhostPrefabFactory.Create(), GhostPrefabPath);
            SaveTempPrefab(WorldStatePrefabFactory.Create(), WorldStatePrefabPath);
            SaveTempPrefab(SessionStatePrefabFactory.Create(), SessionStatePrefabPath);
            Debug.Log("[TLH SETUP] 4 NetworkObject prefabs authored in Assets/Prefabs.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static UniversalRenderPipelineAsset CreateOrUpdateUrp(string assetPath, float renderScale,
            int msaa, int maxAdditionalLights, int mainShadowRes, int additionalShadowRes)
        {
            UniversalRendererData rendererData =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(UrpRenderer);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, UrpRenderer);
                ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);
            }

            UniversalRenderPipelineAsset asset =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            else
            {
                SerializedObject so = new SerializedObject(asset);
                SerializedProperty list = so.FindProperty("m_RendererDataList");
                if (list != null)
                {
                    if (list.arraySize < 1) list.arraySize = 1;
                    list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                ResourceReloader.ReloadAllNullIn(asset, UniversalRenderPipelineAsset.packagePath);
            }

            asset.renderScale = renderScale;
            asset.msaaSampleCount = msaa;
            asset.maxAdditionalLightsCount = maxAdditionalLights;
            asset.mainLightShadowmapResolution = mainShadowRes;
            asset.additionalLightsShadowmapResolution = additionalShadowRes;
            asset.supportsHDR = false;
            asset.supportsCameraDepthTexture = true;
            asset.supportsCameraOpaqueTexture = false;
            asset.useSRPBatcher = true;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static void SetupURP()
        {
            UniversalRenderPipelineAsset low = CreateOrUpdateUrp(UrpLow, 0.70f, 1, 1, 512, 256);
            UniversalRenderPipelineAsset med = CreateOrUpdateUrp(UrpMedium, 0.85f, 1, 2, 1024, 512);
            UniversalRenderPipelineAsset high = CreateOrUpdateUrp(UrpHigh, 1.00f, 2, 4, 2048, 1024);

            GraphicsSettings.defaultRenderPipeline = med;
            GraphicsSettings.useScriptableRenderPipelineBatching = true;

            // Configure the first 3 built-in quality slots (Low, Medium, High) to
            // match QualityController.QualityTier indices 0, 1, 2.
            UniversalRenderPipelineAsset[] assets = { low, med, high };
            for (int i = 0; i < assets.Length && i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = assets[i];
                QualitySettings.shadows = i == 0 ? UnityEngine.ShadowQuality.Disable : UnityEngine.ShadowQuality.HardOnly;
                QualitySettings.shadowResolution = i == 2 ? UnityEngine.ShadowResolution.Medium : UnityEngine.ShadowResolution.Low;
                QualitySettings.pixelLightCount = i == 0 ? 1 : (i == 1 ? 2 : 4);
                QualitySettings.shadowDistance = i == 0 ? 0f : (i == 1 ? 20f : 32f);
                QualitySettings.antiAliasing = 0; // URP MSAA handles this
                QualitySettings.vSyncCount = 0;
            }
            QualitySettings.SetQualityLevel(1, true); // Medium default for Vega 10
            Debug.Log("[TLH SETUP] URP configured: Low / Medium / High (Medium active).");
        }

        public static void SetupPlayerSettings()
        {
            PlayerSettings.companyName = "THE LAST HOUSE";
            PlayerSettings.productName = "THE LAST HOUSE";
            PlayerSettings.applicationIdentifier = "com.thelasthouse.game";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.runInBackground = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel31; // Android 12+
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false; // debug keystore for testing
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new GraphicsDeviceType[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
                new GraphicsDeviceType[] { GraphicsDeviceType.Direct3D11 });
            Debug.Log("[TLH SETUP] Player settings configured (Android 12+, IL2CPP, ARM64, Vulkan/GLES3).");
        }

        private static void CreateScenes()
        {
            CreateScene("01_MainMenu", delegate { AddUiHost("MainMenuUI", typeof(MainMenuUI)); });
            CreateScene("02_Lobby", delegate { AddUiHost("LobbyUI", typeof(LobbyUI)); });
            CreateScene("03_GhostSelection", delegate { AddUiHost("GhostSelectionUI", typeof(GhostSelectionUI)); });
            CreateScene("04_Gameplay", delegate
            {
                GameObject director = new GameObject("GameplayDirector");
                director.AddComponent<GameplayDirector>();
                GameObject level = new GameObject("LevelBuilder");
                level.AddComponent<LevelBuilder>();
                director.GetComponent<GameplayDirector>().Level = level.GetComponent<LevelBuilder>();
            });
            CreateScene("05_Results", delegate { AddUiHost("ResultsUI", typeof(ResultsUI)); });

            string[] paths =
            {
                ScenesDir + "/01_MainMenu.unity",
                ScenesDir + "/02_Lobby.unity",
                ScenesDir + "/03_GhostSelection.unity",
                ScenesDir + "/04_Gameplay.unity",
                ScenesDir + "/05_Results.unity"
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[paths.Length];
            for (int i = 0; i < paths.Length; i++)
                buildScenes[i] = new EditorBuildSettingsScene(paths[i], true);
            EditorBuildSettings.scenes = buildScenes;
            Debug.Log("[TLH SETUP] 5 scenes created and added to Build Settings.");
        }

        private static void CreateScene(string name, Action populate)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject bootGo = new GameObject("GameBootstrap");
            bootGo.AddComponent<GameBootstrap>();

            GameObject nmGo = new GameObject("NetworkManager");
            NetworkManager networkManager = nmGo.AddComponent<NetworkManager>();
            UnityTransport transport = nmGo.AddComponent<UnityTransport>();
            if (networkManager.NetworkConfig == null)
                networkManager.NetworkConfig = new NetworkConfig();
            networkManager.NetworkConfig.NetworkTransport = transport;
            GameNetworkManager net = nmGo.AddComponent<GameNetworkManager>();
            net.PlayerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            net.GhostPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GhostPrefabPath);
            net.WorldStatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorldStatePrefabPath);
            net.SessionStatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SessionStatePrefabPath);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.03f, 1f);
            camGo.AddComponent<AudioListener>();

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.034f;
            RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.05f, 1f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.14f, 0.18f, 1f);

            if (populate != null) populate();

            EditorSceneManager.SaveScene(scene, ScenesDir + "/" + name + ".unity");
        }

        private static void AddUiHost(string goName, Type component)
        {
            GameObject go = new GameObject(goName);
            go.AddComponent(component);
        }

        [MenuItem("THE LAST HOUSE/Build Android APK")]
        public static void BuildAndroid()
        {
            SetupAll();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Android"));
            Directory.CreateDirectory(outDir);
            string output = Path.Combine(outDir, "TheLastHouse.apk");
            BuildPlayerOptions opts = new BuildPlayerOptions();
            opts.scenes = GetEnabledScenePaths();
            opts.locationPathName = output;
            opts.target = BuildTarget.Android;
            opts.options = BuildOptions.Development | BuildOptions.AllowDebugging;
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Android build failed: " + report.summary.result);
            Debug.Log("[TLH BUILD] Android APK succeeded: " + output);
        }

        [MenuItem("THE LAST HOUSE/Build Windows (test)")]
        public static void BuildWindows()
        {
            SetupAll();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows"));
            Directory.CreateDirectory(outDir);
            string output = Path.Combine(outDir, "TheLastHouse.exe");
            BuildPlayerOptions opts = new BuildPlayerOptions();
            opts.scenes = GetEnabledScenePaths();
            opts.locationPathName = output;
            opts.target = BuildTarget.StandaloneWindows64;
            opts.options = BuildOptions.Development | BuildOptions.AllowDebugging;
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Windows build failed: " + report.summary.result);
            Debug.Log("[TLH BUILD] Windows build succeeded: " + output);
        }

        private static string[] GetEnabledScenePaths()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            string[] list = new string[scenes.Length];
            for (int i = 0; i < scenes.Length; i++) list[i] = scenes[i].path;
            return list;
        }
    }
}
