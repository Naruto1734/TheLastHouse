using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Data;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Toggleable inventory overlay using the attached inventory panel art.
    /// Displays keys, fuses and flashlight battery for the local survivor.
    /// </summary>
    [DisallowMultipleComponent]
    public class InventoryUI : MonoBehaviour
    {
        private static GameObject activeCanvas;
        private Text itemsText;
        private PlayerNetworkState localVitals;
        private FlashlightController localFlashlight;

        public static void ToggleInstance()
        {
            if (activeCanvas != null)
            {
                Destroy(activeCanvas);
                activeCanvas = null;
                return;
            }
            activeCanvas = UITheme.Canvas("InventoryCanvas", 140);
            RectTransform root = UITheme.Root(activeCanvas);
            UITheme.FullBackground("Dim", root, null, new Color(0f, 0f, 0f, 0.45f));
            GameObject panel = UITheme.Panel("InventoryPanel", root, UITheme.PanelSolid,
                new Vector2(0.14f, 0.30f), new Vector2(0.86f, 0.70f), Vector2.zero, Vector2.zero);
            Sprite art = UITheme.Ui("inventory_panel");
            if (art != null)
            {
                GameObject artGo = UITheme.FullBackground("PanelArt", panel.transform, art, new Color(0.7f, 0.7f, 0.7f, 0.4f));
                artGo.GetComponent<Image>().raycastTarget = false;
            }
            UITheme.Label("Header", panel.transform, "SURVIVOR INVENTORY", 44, UITheme.Text,
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero);
            InventoryUI ui = panel.AddComponent<InventoryUI>();
            ui.itemsText = UITheme.Label("Items", panel.transform, "", 32, UITheme.Text,
                new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.78f), Vector2.zero, Vector2.zero);
            Button close = UITheme.Button("CloseInventory", panel.transform, "CLOSE", UITheme.Red,
                new Vector2(0.30f, 0.04f), new Vector2(0.70f, 0.14f), Vector2.zero, Vector2.zero, 30);
            close.onClick.AddListener(delegate { ToggleInstance(); });
            ui.Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (itemsText == null) return;
            if (localVitals == null)
            {
                PlayerNetworkState[] states = FindObjectsByType<PlayerNetworkState>(FindObjectsSortMode.None);
                for (int i = 0; i < states.Length; i++) if (states[i] != null && states[i].IsOwner) { localVitals = states[i]; break; }
            }
            if (localFlashlight == null)
            {
                FlashlightController[] lights = FindObjectsByType<FlashlightController>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++) if (lights[i] != null && lights[i].IsOwner) { localFlashlight = lights[i]; break; }
            }
            int keys = localVitals != null ? localVitals.KeysHeld.Value : 0;
            int fuses = localVitals != null ? localVitals.FusesHeld.Value : 0;
            int battery = localFlashlight != null ? Mathf.RoundToInt(localFlashlight.Battery) : 100;
            itemsText.text = "MANSION KEYS: " + keys + " / " + GameConfig.KeysRequired + "\n\n" +
                             "FUSES: " + fuses + " / " + GameConfig.FusesRequired + "\n\n" +
                             "FLASHLIGHT BATTERY: " + battery + "%\n\n" +
                             "GOAL: RESTORE THE FUSE BOX AND ESCAPE WITH ALL 5 PLAYERS.";
        }

        private void OnDestroy()
        {
            if (activeCanvas != null)
            {
                Destroy(activeCanvas);
                activeCanvas = null;
            }
        }
    }
}
