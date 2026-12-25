using UnityEngine;
using TheLastHouse.Audio;
using TheLastHouse.Data;
using TheLastHouse.Ghosts;
using TheLastHouse.Player;

namespace TheLastHouse.Core
{
    /// <summary>
    /// Applies scalable graphics settings tuned for Android 12+, iOS 14+ and a Ryzen 7 3700U /
    /// Vega 10 / 8 GB Windows 11 laptop. Call QualityController.Apply(...) on startup and
    /// from SettingsUI. URP renderer settings (render scale, shadows, post-processing)
    /// should also be set on the UniversalRenderPipelineAsset per Docs/INSPECTOR_SETTINGS.md.
    /// </summary>
    [DisallowMultipleComponent]
    public class QualityController : MonoBehaviour
    {
        public static QualityTier CurrentTier = QualityTier.Medium;
        public static float MasterVolume = 0.9f;
        public static float SfxVolume = 0.85f;
        public static float AmbienceVolume = 0.45f;
        public static float LookSensitivity = 0.0036f;
        public static bool InvertLookY = false;
        public static bool PushToTalk = false;

        private void Awake()
        {
            Load();
            Apply(CurrentTier);
        }

        public static void Load()
        {
            CurrentTier = (QualityTier)Mathf.Clamp(PlayerPrefs.GetInt("tlh_quality", 1), 0, 2);
            MasterVolume = PlayerPrefs.GetFloat("tlh_master", 0.9f);
            SfxVolume = PlayerPrefs.GetFloat("tlh_sfx", 0.85f);
            AmbienceVolume = PlayerPrefs.GetFloat("tlh_ambience", 0.45f);
            LookSensitivity = PlayerPrefs.GetFloat("tlh_look", 0.0036f);
            InvertLookY = PlayerPrefs.GetInt("tlh_invert_y", 0) == 1;
            PushToTalk = PlayerPrefs.GetInt("tlh_ptt", 0) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("tlh_quality", (int)CurrentTier);
            PlayerPrefs.SetFloat("tlh_master", MasterVolume);
            PlayerPrefs.SetFloat("tlh_sfx", SfxVolume);
            PlayerPrefs.SetFloat("tlh_ambience", AmbienceVolume);
            PlayerPrefs.SetFloat("tlh_look", LookSensitivity);
            PlayerPrefs.SetInt("tlh_invert_y", InvertLookY ? 1 : 0);
            PlayerPrefs.SetInt("tlh_ptt", PushToTalk ? 1 : 0);
        }

        public static void Apply(QualityTier tier)
        {
            CurrentTier = tier;
            GameConfig.ApplyTargetFrameRate();
            QualitySettings.vSyncCount = 0;
            if (tier == QualityTier.High)
            {
                QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.shadowDistance = 32f;
                QualitySettings.pixelLightCount = 4;
                RenderSettings.fog = true;
                RenderSettings.fogDensity = 0.028f;
            }
            else if (tier == QualityTier.Medium)
            {
                QualitySettings.shadowResolution = ShadowResolution.Medium;
                QualitySettings.shadowDistance = 20f;
                QualitySettings.pixelLightCount = 2;
                RenderSettings.fog = true;
                RenderSettings.fogDensity = 0.034f;
            }
            else
            {
                QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.shadowDistance = 0f;
                QualitySettings.pixelLightCount = 1;
                RenderSettings.fog = true;
                RenderSettings.fogDensity = 0.042f;
            }

            ApplyAudioAndInput();
            FlashlightController[] lights = FindObjectsByType<FlashlightController>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].ApplyQuality(tier);
            GhostVisuals[] ghosts = FindObjectsByType<GhostVisuals>(FindObjectsSortMode.None);
            for (int i = 0; i < ghosts.Length; i++) if (ghosts[i] != null) ghosts[i].ApplyQuality(tier);
            Save();
        }

        public static void ApplyAudioAndInput()
        {
            AudioManager am = AudioManager.Instance;
            if (am != null) am.SetVolumes(MasterVolume, SfxVolume, AmbienceVolume);
            MobileInputController input = MobileInputController.Instance;
            if (input != null)
            {
                input.LookSensitivityTouch = LookSensitivity;
                input.InvertLookY = InvertLookY;
            }
            Network.GlobalVoiceChat[] voices = FindObjectsByType<Network.GlobalVoiceChat>(FindObjectsSortMode.None);
            for (int i = 0; i < voices.Length; i++) if (voices[i] != null) voices[i].SetPushToTalk(PushToTalk);
        }
    }
}
