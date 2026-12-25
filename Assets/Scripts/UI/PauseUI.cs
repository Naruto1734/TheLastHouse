using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.UI
{
    /// <summary>
    /// In-game pause overlay toggled by the HUD pause button or Escape key.
    /// Network tick stays alive so multiplayer never freezes; only the local controller pauses.
    /// </summary>
    [DisallowMultipleComponent]
    public class PauseUI : MonoBehaviour
    {
        public static PauseUI Instance;

        private GameObject overlay;
        private bool isPaused;
        private FirstPersonController localController;

        private void Awake()
        {
            Instance = this;
            Build();
            overlay.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnPauseToggle += TogglePause;
        }

        private void OnDisable()
        {
            GameEvents.OnPauseToggle -= TogglePause;
        }

        private void Build()
        {
            overlay = UITheme.Canvas("PauseCanvas", 150);
            RectTransform root = UITheme.Root(overlay);
            UITheme.FullBackground("Dim", root, null, new Color(0f, 0f, 0f, 0.78f));
            UITheme.Panel("PausePanel", root, UITheme.PanelSolid,
                new Vector2(0.16f, 0.26f), new Vector2(0.84f, 0.72f), Vector2.zero, Vector2.zero);
            UITheme.Label("PauseTitle", root, "PAUSED", 68, UITheme.Text,
                new Vector2(0.18f, 0.62f), new Vector2(0.82f, 0.70f), Vector2.zero, Vector2.zero);

            Button resume = UITheme.Button("Resume", root, "RESUME", UITheme.Red,
                new Vector2(0.24f, 0.48f), new Vector2(0.76f, 0.56f), Vector2.zero, Vector2.zero, 40);
            resume.onClick.AddListener(delegate { TogglePause(); });

            Button settings = UITheme.Button("Settings", root, "SETTINGS", UITheme.PanelBg,
                new Vector2(0.24f, 0.38f), new Vector2(0.76f, 0.46f), Vector2.zero, Vector2.zero, 36);
            settings.onClick.AddListener(delegate { SettingsUI.Open(overlay); });

            Button leave = UITheme.Button("Leave", root, "LEAVE ROOM", UITheme.PanelBg,
                new Vector2(0.24f, 0.28f), new Vector2(0.76f, 0.36f), Vector2.zero, Vector2.zero, 36);
            leave.onClick.AddListener(LeaveRoom);
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            if (overlay != null) overlay.SetActive(isPaused);
            if (localController == null)
            {
                FirstPersonController[] all = FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].IsOwner) { localController = all[i]; break; }
            }
            if (localController != null) localController.enabled = !isPaused;
        }

        private void LeaveRoom()
        {
            isPaused = false;
            if (overlay != null) overlay.SetActive(false);
            if (localController != null) localController.enabled = true;
            RoomSessionManager room = RoomSessionManager.Instance;
            if (room != null) room.LeaveRoom();
            GameBootstrap boot = GameBootstrap.Instance;
            if (boot != null) boot.LoadMainMenu();
        }
    }
}
