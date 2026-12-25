using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastHouse.Audio
{
    /// <summary>
    /// Central SFX/ambience manager. Loads clips from Assets/Resources/Audio/SFX and
    /// synthesizes procedural fallback clips so the game has audio even before sound design.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance;

        [Header("Sources")]
        public AudioSource CameraSource;
        public AudioSource AmbienceSource;
        public GameObject PositionalEmitterPrefab;

        [Header("Volumes")]
        public float MasterVolume = 0.9f;
        public float SfxVolume = 0.85f;
        public float AmbienceVolume = 0.45f;

        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly List<AudioSource> emitters = new List<AudioSource>();
        private int emitterCursor;
        private const int EmitterPoolSize = 8;
        private const int SampleRate = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadOrSynthesizeClips();
            if (AmbienceSource != null)
            {
                AmbienceSource.loop = true;
                AmbienceSource.spatialBlend = 0f;
                AmbienceSource.volume = AmbienceVolume * MasterVolume;
            }
        }

        private void LoadOrSynthesizeClips()
        {
            string[] names = { "footstep", "door_open", "door_close", "pickup", "flashlight_click",
                               "jumpscare", "whisper", "heartbeat", "ambience" };
            for (int i = 0; i < names.Length; i++)
            {
                string key = names[i];
                AudioClip imported = Resources.Load<AudioClip>("Audio/SFX/" + key);
                if (imported != null) clips[key] = imported;
                else clips[key] = Synthesize(key);
            }
        }

        public void SetVolumes(float master, float sfx, float ambience)
        {
            MasterVolume = Mathf.Clamp01(master);
            SfxVolume = Mathf.Clamp01(sfx);
            AmbienceVolume = Mathf.Clamp01(ambience);
            AudioListener.volume = MasterVolume;
            if (AmbienceSource != null) AmbienceSource.volume = AmbienceVolume * MasterVolume;
        }

        public void PlayAtCamera(string key)
        {
            AudioClip clip;
            if (!clips.TryGetValue(key, out clip)) return;
            if (CameraSource == null)
            {
                Camera mainCam = Camera.main;
                if (mainCam == null) return;
                CameraSource = mainCam.gameObject.AddComponent<AudioSource>();
                CameraSource.spatialBlend = 0f;
            }
            CameraSource.clip = clip;
            CameraSource.volume = SfxVolume * MasterVolume;
            CameraSource.Play();
        }

        public void PlayAtPosition(string key, Vector3 worldPosition)
        {
            AudioClip clip;
            if (!clips.TryGetValue(key, out clip)) return;
            EnsureEmitterPool();
            AudioSource src = emitters[emitterCursor];
            emitterCursor = (emitterCursor + 1) % emitters.Count;
            if (src == null) return;
            src.transform.position = worldPosition;
            src.clip = clip;
            src.spatialBlend = 0.85f;
            src.minDistance = 2f;
            src.maxDistance = 22f;
            src.volume = SfxVolume * MasterVolume;
            src.Play();
        }

        public void StartAmbience()
        {
            AudioClip clip;
            if (AmbienceSource == null || !clips.TryGetValue("ambience", out clip)) return;
            AmbienceSource.clip = clip;
            AmbienceSource.volume = AmbienceVolume * MasterVolume;
            AmbienceSource.Play();
        }

        public void StopAmbience()
        {
            if (AmbienceSource != null) AmbienceSource.Stop();
        }

        private void EnsureEmitterPool()
        {
            if (emitters.Count >= EmitterPoolSize) return;
            for (int i = emitters.Count; i < EmitterPoolSize; i++)
            {
                GameObject go = PositionalEmitterPrefab != null
                    ? Instantiate(PositionalEmitterPrefab)
                    : new GameObject("SFX_Emitter_" + i);
                AudioSource src = go.GetComponent<AudioSource>();
                if (src == null) src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                emitters.Add(src);
            }
        }

        private static AudioClip Synthesize(string key)
        {
            float seconds = 0.12f;
            if (key == "ambience") seconds = 6f;
            else if (key == "jumpscare") seconds = 1.15f;
            else if (key == "door_open" || key == "door_close") seconds = 0.75f;
            else if (key == "whisper") seconds = 1.4f;
            else if (key == "heartbeat") seconds = 0.55f;

            int length = Mathf.FloorToInt(seconds * SampleRate);
            float[] data = new float[length];
            System.Random rnd = new System.Random(key.GetHashCode());
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)length;
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                float s = 0f;
                if (key == "footstep") s = noise * Mathf.Exp(-t * 32f) * 0.65f + Mathf.Sin(t * 180f) * Mathf.Exp(-t * 26f) * 0.2f;
                else if (key == "flashlight_click") s = (i < 220 ? noise * 0.8f : 0f) + Mathf.Sin(t * 2400f) * Mathf.Exp(-t * 90f) * 0.25f;
                else if (key == "pickup") s = Mathf.Sin(t * 620f + phase) * Mathf.Exp(-t * 9f) * 0.32f;
                else if (key == "door_open" || key == "door_close")
                {
                    float sweep = key == "door_open" ? (240f + u * 160f) : (360f - u * 170f);
                    phase += sweep * 6.28318f / SampleRate;
                    s = (Mathf.Sin(phase) * 0.18f + noise * 0.06f) * Mathf.Sin(u * Mathf.PI);
                }
                else if (key == "jumpscare")
                {
                    float env = Mathf.Exp(-t * 2.6f) * Mathf.Min(1f, t * 40f);
                    s = (noise * 0.72f + Mathf.Sin(t * 92f) * 0.35f + Mathf.Sin(t * 184f) * 0.22f) * env;
                }
                else if (key == "whisper")
                {
                    float env = Mathf.Sin(u * Mathf.PI) * (0.55f + 0.45f * Mathf.Sin(t * 7f));
                    s = noise * env * 0.18f;
                }
                else if (key == "heartbeat")
                {
                    float beat = Mathf.Exp(-Mathf.Abs(t - 0.08f) * 40f) + Mathf.Exp(-Mathf.Abs(t - 0.26f) * 46f) * 0.7f;
                    s = Mathf.Sin(t * 95f) * beat * 0.45f;
                }
                else // low haunted drone ambience
                {
                    float swell = 0.7f + 0.3f * Mathf.Sin(t * 0.9f);
                    s = (Mathf.Sin(t * 43f) * 0.08f + Mathf.Sin(t * 64.5f) * 0.05f + noise * 0.008f) * swell;
                }
                data[i] = Mathf.Clamp(s, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create("synth_" + key, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
