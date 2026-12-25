using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using TheLastHouse.Audio;
using TheLastHouse.Network;
using TheLastHouse.Data;

namespace TheLastHouse.Core
{
    /// <summary>
    /// Persistent bootstrap object. Add to the initial MainMenu scene on an empty GameObject.
    /// Holds the local SessionConfig, initializes Unity services once, ensures core runtime
    /// managers exist, and owns scene flow.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance;

        [Header("Scene Names")]
        public string MainMenuScene = "01_MainMenu";
        public string LobbyScene = "02_Lobby";
        public string GhostSelectScene = "03_GhostSelection";
        public string GameplayScene = "04_Gameplay";
        public string ResultsScene = "05_Results";

        [Header("Quality")]
        public bool ApplyMobileFrameCap = true;

        public SessionConfig Session = new SessionConfig();
        public bool ServicesInitialized { get; private set; }
        public string ServiceError { get; private set; }

        public event Action OnServicesReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (ApplyMobileFrameCap) GameConfig.ApplyTargetFrameRate();
            Session.ClampAndFillGhosts();

            EnsureCoreRuntime();
        }

        /// <summary>
        /// Creates any core manager that was not placed manually in the MainMenu scene,
        /// so the project runs even from a blank scene containing only GameBootstrap.
        /// </summary>
        private void EnsureCoreRuntime()
        {
            if (AudioManager.Instance == null) gameObject.AddComponent<AudioManager>();
            if (FindFirstObjectByType<QualityController>() == null) gameObject.AddComponent<QualityController>();
            if (RoomSessionManager.Instance == null) gameObject.AddComponent<RoomSessionManager>();
            if (NetworkManager.Singleton == null)
            {
                GameObject nmGo = new GameObject("NetworkManager");
                nmGo.AddComponent<NetworkManager>();
                nmGo.AddComponent<UnityTransport>();
                nmGo.AddComponent<GameNetworkManager>();
            }
            else if (GameNetworkManager.Instance == null)
            {
                NetworkManager.Singleton.gameObject.AddComponent<GameNetworkManager>();
            }
        }

        private void Start()
        {
            InitializeServices();
        }

        /// <summary>
        /// Initializes Unity Authentication, Lobby and Relay services in the background.
        /// Offline/LAN play still works if this fails (ServiceError is set).
        /// </summary>
        public void InitializeServices()
        {
            if (ServicesInitialized) return;
            try
            {
                Task init = Unity.Services.Core.UnityServices.InitializeAsync();
                if (init == null)
                {
                    ServiceError = "Unity Services unavailable - offline LAN mode active.";
                    return;
                }
                init.ContinueWith(delegate(Task t)
                {
                    if (t != null && t.IsFaulted)
                    {
                        ServiceError = "Unity Services offline - LAN mode active.";
                        if (OnServicesReady != null) OnServicesReady();
                        return;
                    }
                    try
                    {
                        Unity.Services.Authentication.IAuthenticationService auth =
                            Unity.Services.Authentication.AuthenticationService.Instance;
                        if (auth == null)
                        {
                            ServiceError = "Authentication service unavailable - LAN mode active.";
                            if (OnServicesReady != null) OnServicesReady();
                            return;
                        }
                        Task signIn = auth.IsSignedIn ? null : auth.SignInAnonymouslyAsync();
                        if (signIn != null)
                        {
                            signIn.ContinueWith(delegate(Task s)
                            {
                                if (s != null && s.IsFaulted)
                                {
                                    ServiceError = "Anonymous sign-in failed - LAN mode active.";
                                    if (OnServicesReady != null) OnServicesReady();
                                    return;
                                }
                                ServicesInitialized = true;
                                string pid = auth.PlayerId;
                                Session.DisplayName = "Survivor-" +
                                    (string.IsNullOrEmpty(pid) ? "0000" : pid.Substring(0, Mathf.Min(4, pid.Length)));
                                if (OnServicesReady != null) OnServicesReady();
                            });
                            return;
                        }
                        ServicesInitialized = true;
                        string existingId = auth.PlayerId;
                        Session.DisplayName = "Survivor-" + (string.IsNullOrEmpty(existingId) ? "0000" : existingId.Substring(0, Mathf.Min(4, existingId.Length)));
                    }
                    catch (Exception e)
                    {
                        ServiceError = "Anonymous sign-in failed: " + e.Message;
                        ServicesInitialized = false;
                    }
                    if (OnServicesReady != null) OnServicesReady();
                });
            }
            catch (Exception e)
            {
                ServiceError = "Service init failed: " + e.Message;
            }
        }

        public void LoadMainMenu()
        {
            GameEvents.Clear();
            SceneManager.LoadScene(MainMenuScene);
        }

        public void LoadLobby()
        {
            GameEvents.Clear();
            SceneManager.LoadScene(LobbyScene);
        }

        public void LoadGhostSelection()
        {
            GameEvents.Clear();
            SceneManager.LoadScene(GhostSelectScene);
        }

        public void LoadGameplay()
        {
            GameEvents.Clear();
            Session.ClampAndFillGhosts();
            SceneManager.LoadScene(GameplayScene);
        }

        public void LoadResults()
        {
            GameEvents.Clear();
            SceneManager.LoadScene(ResultsScene);
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}
