using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Core;
using TheLastHouse.Data;

namespace TheLastHouse.Ghosts
{
    /// <summary>
    /// First-person jumpscare feedback on the local player's camera: violent camera shake,
    /// red blood flash, full-screen ghost face from the concept art, and a piercing stinger.
    /// Subscribes to GameEvents.OnJumpscare so it works for every ghost and RPC path.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class JumpscareEffect : MonoBehaviour
    {
        [Header("Shake")]
        public float ShakeDuration = 0.65f;
        public float ShakeAmplitude = 3.8f;
        public float RollAmplitude = 6.5f;

        [Header("Overlay")]
        public float FlashDuration = 1.05f;
        public Color FlashColor = new Color(0.75f, 0.02f, 0.03f, 0.85f);
        public int OverlaySortingOrder = 200;

        private Camera cam;
        private GameObject overlayRoot;
        private Image faceImage;
        private Image flashImage;
        private float shakeTimer;
        private float flashTimer;
        private Quaternion baseLocalRotation;
        private bool hasBaseRotation;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            baseLocalRotation = transform.localRotation;
            hasBaseRotation = true;
            BuildOverlay();
        }

        private void OnEnable()
        {
            GameEvents.OnJumpscare += HandleJumpscare;
        }

        private void OnDisable()
        {
            GameEvents.OnJumpscare -= HandleJumpscare;
        }

        private void OnDestroy()
        {
            if (overlayRoot != null) Destroy(overlayRoot);
        }

        private void BuildOverlay()
        {
            overlayRoot = new GameObject("JumpscareOverlay");
            Canvas canvas = overlayRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OverlaySortingOrder;
            overlayRoot.AddComponent<CanvasScaler>();
            overlayRoot.AddComponent<GraphicRaycaster>();
            overlayRoot.SetActive(false);

            GameObject flashGo = new GameObject("RedFlash");
            flashGo.AddComponent<RectTransform>();
            flashGo.transform.SetParent(overlayRoot.transform, false);
            Stretch((RectTransform)flashGo.transform);
            flashImage = flashGo.AddComponent<Image>();
            flashImage.color = new Color(FlashColor.r, FlashColor.g, FlashColor.b, 0f);
            flashImage.raycastTarget = false;

            GameObject faceGo = new GameObject("GhostFace");
            faceGo.AddComponent<RectTransform>();
            faceGo.transform.SetParent(overlayRoot.transform, false);
            RectTransform faceRect = (RectTransform)faceGo.transform;
            faceRect.anchorMin = new Vector2(0.18f, 0.16f);
            faceRect.anchorMax = new Vector2(0.82f, 0.84f);
            faceRect.offsetMin = Vector2.zero;
            faceRect.offsetMax = Vector2.zero;
            faceImage = faceGo.AddComponent<Image>();
            faceImage.color = new Color(1f, 1f, 1f, 0f);
            faceImage.raycastTarget = false;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void HandleJumpscare(GhostType ghost)
        {
            shakeTimer = ShakeDuration;
            flashTimer = FlashDuration;
            if (overlayRoot != null) overlayRoot.SetActive(true);
            if (faceImage != null)
            {
                Sprite portrait = LoadPortrait(ghost);
                faceImage.sprite = portrait;
                faceImage.color = new Color(1f, 1f, 1f, 0.96f);
            }
            if (flashImage != null) flashImage.color = FlashColor;
        }

        private static Sprite LoadPortrait(GhostType ghost)
        {
            string[] names = { "ghost_stalker", "ghost_shadow", "ghost_crawler", "ghost_mimic", "ghost_phantom_placeholder" };
            int idx = (int)ghost;
            if (idx < 0 || idx >= names.Length) idx = 0;
            return Resources.Load<Sprite>("Art/Ghosts/" + names[idx]);
        }

        private void Update()
        {
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                float strength = Mathf.Clamp01(shakeTimer / ShakeDuration);
                float rx = Mathf.Sin(Time.time * 62f) * ShakeAmplitude * strength;
                float ry = Mathf.Cos(Time.time * 49f) * ShakeAmplitude * strength;
                float rz = Mathf.Sin(Time.time * 37f) * RollAmplitude * strength;
                transform.localRotation = baseLocalRotation * Quaternion.Euler(rx, ry, rz);
                if (shakeTimer <= 0f && hasBaseRotation) transform.localRotation = baseLocalRotation;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(flashTimer / FlashDuration);
                if (flashImage != null)
                {
                    Color c = flashImage.color;
                    c.a = FlashColor.a * t;
                    flashImage.color = c;
                }
                if (faceImage != null)
                {
                    Color fc = faceImage.color;
                    fc.a = t > 0.72f ? 0.96f : t * 2.4f;
                    faceImage.color = fc;
                    float zoom = 1.05f + (1f - t) * 0.28f;
                    faceImage.transform.localScale = Vector3.one * zoom;
                }
                if (flashTimer <= 0f && overlayRoot != null) overlayRoot.SetActive(false);
            }
        }
    }
}
