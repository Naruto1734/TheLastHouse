using UnityEngine;
using Unity.Netcode;
using TheLastHouse.Core;
using TheLastHouse.Data;
using TheLastHouse.Network;

namespace TheLastHouse.Player
{
    /// <summary>
    /// URP spot flashlight with realistic battery drain, low-battery flicker and click SFX.
    /// Light range/shadows are scaled by the active QualityTier for mobile performance.
    /// </summary>
    [RequireComponent(typeof(PlayerNetworkState))]
    public class FlashlightController : NetworkBehaviour
    {
        [Header("Light")]
        public Light SpotLight;
        public float BaseIntensity = 3.4f;
        public float BaseRange = 21f;
        public float SpotAngle = 42f;
        public Color LightColor = new Color(0.94f, 0.96f, 1f, 1f);

        [Header("Battery")]
        public float Battery = GameConfig.MaxBattery;
        public float DrainPerSecond = GameConfig.BatteryDrainPerSecond;

        [Header("Audio")]
        public AudioSource ClickAudio;
        public AudioClip ClickClip;

        public bool IsOn { get; private set; }
        private PlayerNetworkState vitals;
        private float flickerTimer;
        private float currentIntensity;

        private void Awake()
        {
            vitals = GetComponent<PlayerNetworkState>();
            if (SpotLight != null)
            {
                SpotLight.type = LightType.Spot;
                SpotLight.color = LightColor;
                SpotLight.range = BaseRange;
                SpotLight.spotAngle = SpotAngle;
                SpotLight.intensity = 0f;
                SpotLight.bounceIntensity = 0.35f;
                SpotLight.shadows = LightShadows.None;
            }
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            enabled = IsOwner;
            if (!IsOwner && SpotLight != null)
            {
                SpotLight.enabled = false;
            }
        }

        public void ApplyQuality(QualityTier tier)
        {
            if (SpotLight == null) return;
            if (tier == QualityTier.High)
            {
                SpotLight.shadows = LightShadows.Soft;
                SpotLight.range = BaseRange;
                SpotLight.intensity = BaseIntensity;
            }
            else if (tier == QualityTier.Medium)
            {
                SpotLight.shadows = LightShadows.Hard;
                SpotLight.range = BaseRange * 0.9f;
                SpotLight.intensity = BaseIntensity;
            }
            else
            {
                SpotLight.shadows = LightShadows.None;
                SpotLight.range = BaseRange * 0.78f;
                SpotLight.intensity = BaseIntensity * 1.15f;
            }
        }

        public void Toggle()
        {
            if (Battery <= 0.5f && !IsOn)
            {
                GameEvents.Toast("FLASHLIGHT BATTERY EMPTY. FIND A BATTERY.");
                return;
            }
            IsOn = !IsOn;
            if (ClickAudio != null && ClickClip != null)
            {
                ClickAudio.clip = ClickClip;
                ClickAudio.PlayOneShot(ClickClip, 0.5f);
            }
            if (vitals != null) vitals.FlashlightOn.Value = IsOn;
        }

        public void AddBattery(float amount)
        {
            Battery = Mathf.Min(GameConfig.MaxBattery, Battery + amount);
        }

        private void Update()
        {
            if (!IsOwner || SpotLight == null) return;
            if (IsOn)
            {
                Battery = Mathf.Max(0f, Battery - DrainPerSecond * Time.deltaTime);
                if (Battery <= 0f)
                {
                    IsOn = false;
                    if (vitals != null) vitals.FlashlightOn.Value = false;
                    GameEvents.Toast("FLASHLIGHT DIED.");
                }
            }

            float target = IsOn ? BaseIntensity : 0f;
            if (IsOn && Battery < 18f)
            {
                flickerTimer += Time.deltaTime;
                if (flickerTimer > 0.08f)
                {
                    flickerTimer = 0f;
                    target *= Random.Range(0.15f, 1f) * (Battery / 18f);
                }
            }
            currentIntensity = Mathf.Lerp(currentIntensity, target, Mathf.Clamp01(Time.deltaTime * 16f));
            SpotLight.intensity = currentIntensity;
        }
    }
}
