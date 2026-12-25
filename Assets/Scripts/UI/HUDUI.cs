using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Data;
using Unity.Netcode;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.UI
{
    /// <summary>
    /// First-person mobile HUD matching the concept art: transparent joystick bottom-left,
    /// look zone, flashlight/run/crouch/interact/pause/mic/inventory buttons, battery %,
    /// health, 5-player team status, objective banner and unobstructed center view.
    /// </summary>
    [DisallowMultipleComponent]
    public class HUDUI : MonoBehaviour
    {
        [Header("Runtime")]
        public bool ShowTouchControls = true;

        private Text objectiveText;
        private Text toastText;
        private Text promptText;
        private Text batteryText;
        private Text healthText;
        private Text teamText;
        private float toastTimer;
        private PlayerNetworkState localVitals;
        private FlashlightController localFlashlight;
        private GameSessionState session;

        private void Start()
        {
            Build();
            GameEvents.OnObjectiveChanged += SetObjective;
            GameEvents.OnToast += ShowToast;
            GameEvents.OnInteractPrompt += SetInteractPrompt;
            ShowToast("ALL 5 PLAYERS MUST ESCAPE TOGETHER.");
        }

        private void OnDestroy()
        {
            GameEvents.OnObjectiveChanged -= SetObjective;
            GameEvents.OnToast -= ShowToast;
            GameEvents.OnInteractPrompt -= SetInteractPrompt;
        }

        private void Build()
        {
            GameObject canvas = UITheme.Canvas("HUDCanvas", 20);
            RectTransform root = UITheme.Root(canvas);

            // Transparent full-screen look zone behind all controls; never blocks center vision.
            GameObject lookGo = UITheme.Panel("LookZone", root, new Color(0, 0, 0, 0),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            lookGo.AddComponent<TouchLookZone>();

            // Objective banner (top center)
            UITheme.Panel("ObjectiveBg", root, UITheme.PanelTransparent,
                new Vector2(0.10f, 0.90f), new Vector2(0.90f, 0.97f), Vector2.zero, Vector2.zero);
            objectiveText = UITheme.Label("Objective", root, "Find the key and escape together.", 26, UITheme.Text,
                new Vector2(0.11f, 0.90f), new Vector2(0.89f, 0.97f), Vector2.zero, Vector2.zero);

            // Toast / prompt (below center, leaving exact center unobstructed)
            toastText = UITheme.Label("Toast", root, "", 30, UITheme.Red,
                new Vector2(0.08f, 0.74f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero);
            promptText = UITheme.Label("InteractPrompt", root, "", 32, UITheme.Text,
                new Vector2(0.15f, 0.39f), new Vector2(0.85f, 0.45f), Vector2.zero, Vector2.zero);

            // Battery + health top-left readouts
            UITheme.Panel("VitalsBg", root, UITheme.PanelTransparent,
                new Vector2(0.02f, 0.80f), new Vector2(0.34f, 0.88f), Vector2.zero, Vector2.zero);
            batteryText = UITheme.Label("BatteryText", root, "BATTERY 100%", 24, UITheme.Text,
                new Vector2(0.03f, 0.84f), new Vector2(0.33f, 0.88f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
            healthText = UITheme.Label("HealthText", root, "HEALTH 100%", 24, UITheme.Text,
                new Vector2(0.03f, 0.80f), new Vector2(0.33f, 0.84f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);

            // 5-player team status top-right
            UITheme.Panel("TeamBg", root, UITheme.PanelTransparent,
                new Vector2(0.66f, 0.80f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero);
            teamText = UITheme.Label("TeamStatus", root, "TEAM 0/5 SAFE", 24, UITheme.Text,
                new Vector2(0.67f, 0.80f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero, TextAnchor.MiddleRight);

            if (!ShowTouchControls) return;

            // Transparent virtual joystick bottom-left
            GameObject joyBg = UITheme.Panel("JoystickBase", root, new Color(0.08f, 0.08f, 0.09f, 0.22f),
                new Vector2(0.03f, 0.03f), new Vector2(0.36f, 0.25f), Vector2.zero, Vector2.zero);
            GameObject knob = UITheme.Panel("JoystickKnob", joyBg.transform, new Color(0.85f, 0.82f, 0.78f, 0.35f),
                new Vector2(0.35f, 0.30f), new Vector2(0.65f, 0.70f), Vector2.zero, Vector2.zero);
            VirtualJoystick joystick = joyBg.AddComponent<VirtualJoystick>();
            joystick.BaseArea = (RectTransform)joyBg.transform;
            joystick.Knob = (RectTransform)knob.transform;
            joystick.KnobRadius = 95f;

            // Right-side action cluster: interact, flashlight, run, crouch, mic, inventory, pause
            AddTouchButton(root, "Interact", "ic_interact", TouchButton.ActionKind.Interact,
                TouchButton.Mode.OneShot, new Vector2(0.80f, 0.29f), new Vector2(0.98f, 0.39f));
            AddTouchButton(root, "Flashlight", "ic_flashlight", TouchButton.ActionKind.Flashlight,
                TouchButton.Mode.Toggle, new Vector2(0.63f, 0.20f), new Vector2(0.79f, 0.29f));
            AddTouchButton(root, "Run", "ic_run", TouchButton.ActionKind.Run,
                TouchButton.Mode.Hold, new Vector2(0.81f, 0.18f), new Vector2(0.97f, 0.27f));
            AddTouchButton(root, "Crouch", "ic_crouch", TouchButton.ActionKind.Crouch,
                TouchButton.Mode.Toggle, new Vector2(0.63f, 0.10f), new Vector2(0.79f, 0.19f));
            AddTouchButton(root, "Inventory", "ic_inventory", TouchButton.ActionKind.Inventory,
                TouchButton.Mode.OneShot, new Vector2(0.41f, 0.03f), new Vector2(0.55f, 0.11f));
            AddTouchButton(root, "Mic", "ic_microphone", TouchButton.ActionKind.Microphone,
                TouchButton.Mode.Toggle, new Vector2(0.40f, 0.13f), new Vector2(0.54f, 0.21f));
            AddTouchButton(root, "Pause", "ic_pause", TouchButton.ActionKind.Pause,
                TouchButton.Mode.OneShot, new Vector2(0.87f, 0.91f), new Vector2(0.98f, 0.98f));
        }

        private static void AddTouchButton(RectTransform root, string name, string icon,
            TouchButton.ActionKind action, TouchButton.Mode mode, Vector2 min, Vector2 max)
        {
            GameObject go = UITheme.Panel(name + "Button", root, UITheme.PanelTransparent, min, max, Vector2.zero, Vector2.zero);
            TouchButton btn = go.AddComponent<TouchButton>();
            GameObject iconGo = new GameObject(name + "Icon");
            iconGo.AddComponent<RectTransform>();
            iconGo.transform.SetParent(go.transform, false);
            RectTransform ir = (RectTransform)iconGo.transform;
            ir.anchorMin = new Vector2(0.14f, 0.14f);
            ir.anchorMax = new Vector2(0.86f, 0.86f);
            ir.offsetMin = Vector2.zero;
            ir.offsetMax = Vector2.zero;
            Image img = iconGo.AddComponent<Image>();
            img.raycastTarget = false;
            btn.Configure(action, mode, icon, img, go.GetComponent<Image>());
        }

        private void Update()
        {
            if (localVitals == null)
            {
                PlayerNetworkState[] states = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None);
                for (int i = 0; i < states.Length; i++)
                {
                    if (states[i] != null && states[i].IsOwner) { localVitals = states[i]; break; }
                }
            }
            if (localFlashlight == null)
            {
                FlashlightController[] lights = FindObjectsByType<FlashlightController>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] != null && lights[i].IsOwner) { localFlashlight = lights[i]; break; }
                }
            }
            if (session == null && GameNetworkManager.Instance != null)
            {
                session = GameNetworkManager.Instance.SessionState;
            }

            float battery = localFlashlight != null ? localFlashlight.Battery : GameConfig.MaxBattery;
            float health = localVitals != null ? localVitals.Health.Value : GameConfig.MaxHealth;
            if (batteryText != null) batteryText.text = "BATTERY " + Mathf.RoundToInt(battery) + "%";
            if (healthText != null) healthText.text = "HEALTH " + Mathf.RoundToInt(health) + "%";

            if (teamText != null && session != null)
            {
                int alive = 0;
                NetworkManager nm = NetworkManager.Singleton;
                if (nm != null)
                {
                    foreach (System.Collections.Generic.KeyValuePair<ulong, NetworkClient> pair in nm.ConnectedClients)
                    {
                        if (pair.Value.PlayerObject == null) continue;
                        PlayerNetworkState ps = pair.Value.PlayerObject.GetComponent<PlayerNetworkState>();
                        if (ps != null && ps.VitalState.Value == (int)PlayerVitalState.Alive) alive++;
                    }
                }
                teamText.text = "TEAM " + session.EscapedCount.Value + "/5 ESCAPED | " + alive + " ALIVE";
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastText != null) toastText.text = "";
            }
        }

        private void SetObjective(string text)
        {
            if (objectiveText != null) objectiveText.text = text;
        }

        private void SetInteractPrompt(string text)
        {
            if (promptText != null) promptText.text = string.IsNullOrEmpty(text) ? "" : "[ INTERACT ]  " + text;
        }

        private void ShowToast(string text)
        {
            if (toastText != null) toastText.text = text;
            toastTimer = 3.5f;
        }
    }
}
