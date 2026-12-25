using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Data;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Reusable settings overlay reachable from MainMenu and PauseUI.
    /// Controls graphics quality tier, master/SFX/ambience volume, look sensitivity,
    /// invert Y, and push-to-talk voice mode; persists to PlayerPrefs.
    /// </summary>
    [DisallowMultipleComponent]
    public class SettingsUI : MonoBehaviour
    {
        private static GameObject activePanel;

        private Text qualityText;
        private Text volumeText;
        private Text sensitivityText;
        private Text pttText;
        private GameObject closeButton;

        public static void Open(GameObject parentCanvas)
        {
            if (activePanel != null)
            {
                Destroy(activePanel);
                activePanel = null;
                return;
            }
            GameObject host = parentCanvas != null ? parentCanvas : UITheme.Canvas("SettingsCanvas", 160);
            GameObject panel = UITheme.Panel("SettingsPanel", host.transform, UITheme.PanelSolid,
                new Vector2(0.10f, 0.14f), new Vector2(0.90f, 0.86f), Vector2.zero, Vector2.zero);
            SettingsUI ui = panel.AddComponent<SettingsUI>();
            ui.closeButton = host;
            ui.Build(panel.transform);
            activePanel = panel;
        }

        private void Build(Transform parent)
        {
            QualityController.Load();
            UITheme.Label("Title", parent, "SETTINGS", 60, UITheme.Text,
                new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);

            qualityText = UITheme.Label("QualityValue", parent, "GRAPHICS: " + QualityController.CurrentTier,
                34, UITheme.Red, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.86f), Vector2.zero, Vector2.zero);
            Button quality = UITheme.Button("CycleQuality", parent, "CHANGE GRAPHICS (LOW / MEDIUM / HIGH)",
                UITheme.PanelBg, new Vector2(0.10f, 0.68f), new Vector2(0.90f, 0.77f), Vector2.zero, Vector2.zero, 30);
            quality.onClick.AddListener(CycleQuality);

            volumeText = UITheme.Label("VolumeValue", parent,
                "MASTER " + Mathf.RoundToInt(QualityController.MasterVolume * 100) + "%   SFX " +
                Mathf.RoundToInt(QualityController.SfxVolume * 100) + "%   AMBIENCE " +
                Mathf.RoundToInt(QualityController.AmbienceVolume * 100) + "%",
                28, UITheme.Text, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.64f), Vector2.zero, Vector2.zero);
            Button volume = UITheme.Button("CycleVolume", parent, "ADJUST AUDIO LEVELS",
                UITheme.PanelBg, new Vector2(0.10f, 0.46f), new Vector2(0.90f, 0.55f), Vector2.zero, Vector2.zero, 30);
            volume.onClick.AddListener(CycleVolume);

            sensitivityText = UITheme.Label("SensitivityValue", parent,
                "LOOK SENSITIVITY: " + (QualityController.LookSensitivity * 1000f).ToString("F1") +
                (QualityController.InvertLookY ? "   |   INVERT Y: ON" : "   |   INVERT Y: OFF"),
                26, UITheme.Text, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero);
            Button sensitivity = UITheme.Button("CycleSensitivity", parent, "ADJUST LOOK / INVERT Y",
                UITheme.PanelBg, new Vector2(0.10f, 0.24f), new Vector2(0.90f, 0.33f), Vector2.zero, Vector2.zero, 30);
            sensitivity.onClick.AddListener(CycleSensitivity);

            pttText = UITheme.Label("VoiceValue", parent,
                "VOICE: " + (QualityController.PushToTalk ? "PUSH TO TALK (V)" : "ALWAYS ON (MUTE VIA MIC BUTTON)"),
                26, UITheme.Text, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.22f), Vector2.zero, Vector2.zero);
            Button voice = UITheme.Button("TogglePTT", parent, "TOGGLE VOICE MODE",
                UITheme.PanelBg, new Vector2(0.10f, 0.05f), new Vector2(0.55f, 0.13f), Vector2.zero, Vector2.zero, 28);
            voice.onClick.AddListener(ToggleVoice);

            Button close = UITheme.Button("CloseSettings", parent, "CLOSE", UITheme.Red,
                new Vector2(0.60f, 0.05f), new Vector2(0.90f, 0.13f), Vector2.zero, Vector2.zero, 30);
            close.onClick.AddListener(Close);
        }

        private void CycleQuality()
        {
            int next = ((int)QualityController.CurrentTier + 1) % 3;
            QualityController.Apply((QualityTier)next);
            qualityText.text = "GRAPHICS: " + QualityController.CurrentTier;
        }

        private void CycleVolume()
        {
            float m = QualityController.MasterVolume;
            if (m < 0.34f) { QualityController.MasterVolume = 0.9f; QualityController.SfxVolume = 0.85f; QualityController.AmbienceVolume = 0.45f; }
            else if (m < 0.7f) { QualityController.MasterVolume = 0.6f; QualityController.SfxVolume = 0.65f; QualityController.AmbienceVolume = 0.35f; }
            else { QualityController.MasterVolume = 0.35f; QualityController.SfxVolume = 0.45f; QualityController.AmbienceVolume = 0.2f; }
            QualityController.ApplyAudioAndInput();
            QualityController.Save();
            volumeText.text = "MASTER " + Mathf.RoundToInt(QualityController.MasterVolume * 100) + "%   SFX " +
                              Mathf.RoundToInt(QualityController.SfxVolume * 100) + "%   AMBIENCE " +
                              Mathf.RoundToInt(QualityController.AmbienceVolume * 100) + "%";
        }

        private void CycleSensitivity()
        {
            if (QualityController.LookSensitivity < 0.0045f) QualityController.LookSensitivity = 0.006f;
            else if (QualityController.LookSensitivity < 0.007f) QualityController.LookSensitivity = 0.0036f;
            else QualityController.LookSensitivity = 0.0022f;
            QualityController.InvertLookY = !QualityController.InvertLookY;
            QualityController.ApplyAudioAndInput();
            QualityController.Save();
            sensitivityText.text = "LOOK SENSITIVITY: " + (QualityController.LookSensitivity * 1000f).ToString("F1") +
                                   (QualityController.InvertLookY ? "   |   INVERT Y: ON" : "   |   INVERT Y: OFF");
        }

        private void ToggleVoice()
        {
            QualityController.PushToTalk = !QualityController.PushToTalk;
            QualityController.ApplyAudioAndInput();
            QualityController.Save();
            pttText.text = "VOICE: " + (QualityController.PushToTalk ? "PUSH TO TALK (V)" : "ALWAYS ON (MUTE VIA MIC BUTTON)");
        }

        private void Close()
        {
            CloseActive();
        }

        public static void CloseActive()
        {
            if (activePanel != null)
            {
                Destroy(activePanel);
                activePanel = null;
            }
        }

        private void OnDestroy()
        {
            if (activePanel == gameObject) activePanel = null;
        }
    }
}
