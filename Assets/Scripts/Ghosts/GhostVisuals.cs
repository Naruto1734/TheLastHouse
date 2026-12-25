using UnityEngine;
using Unity.Netcode;
using TheLastHouse.Data;
using TheLastHouse.World;

namespace TheLastHouse.Ghosts
{
    /// <summary>
    /// Procedural 3D ghost body with a distinct terrifying silhouette for each of the five ghosts.
    /// Built from real meshes and materials (no billboards or slideshow sprites). Every client
    /// renders the replicated ghost by reading GhostController.StateValue / IsVisible.
    /// Replace the generated rig with a Blender/GLB skinned mesh + Animator controller later
    /// by disabling BuildOnAwake and assigning custom torso/head/limb transforms.
    /// </summary>
    public class GhostVisuals : NetworkBehaviour
    {
        [Header("Rig Build")]
        public bool BuildOnAwake = true;
        public bool CastShadows = false; // ghosts intentionally cast no shadows on mobile

        [Header("Runtime References")]
        public Transform BodyRoot;
        public Transform Head;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform LeftLeg;
        public Transform RightLeg;
        public MeshRenderer[] BodyRenderers;
        public Renderer[] EyeRenderers;
        public Light AuraLight;

        private GhostController controller;
        private GhostDefinition definition;
        private float bobPhase;
        private float jumpscareFlash;
        private float fadeAlpha = 1f;
        private Material eyeMat;
        private Material bodyMat;
        private Material shroudMat;

        private void Awake()
        {
            controller = GetComponent<GhostController>();
            if (controller != null) definition = controller.Definition;
            if (definition == null && controller != null)
            {
                GhostDefinition[] defaults = GhostDefinition.CreateDefaults();
                definition = defaults[0];
            }
            if (BuildOnAwake) BuildBody();
        }

        public void ApplyDefinition(GhostDefinition def)
        {
            definition = def;
            if (BuildOnAwake) BuildBody();
        }

        private void BuildBody()
        {
            if (BodyRoot != null) Destroy(BodyRoot.gameObject);
            BodyRoot = new GameObject("GhostBody").transform;
            BodyRoot.SetParent(transform, false);

            GhostType type = definition != null ? definition.Type : GhostType.Stalker;
            Color accent = definition != null ? definition.AccentColor : new Color(0.72f, 0.08f, 0.10f, 1f);
            Color skin = new Color(0.62f, 0.60f, 0.57f, 1f);
            Color cloth = new Color(0.07f, 0.06f, 0.07f, 1f);
            if (type == GhostType.Shadow) { skin = new Color(0.03f, 0.03f, 0.05f, 1f); cloth = new Color(0.02f, 0.02f, 0.03f, 1f); }
            else if (type == GhostType.Crawler) { skin = new Color(0.48f, 0.43f, 0.40f, 1f); cloth = new Color(0.16f, 0.10f, 0.09f, 1f); }
            else if (type == GhostType.Mimic) { skin = new Color(0.78f, 0.74f, 0.68f, 1f); cloth = new Color(0.14f, 0.12f, 0.13f, 1f); }
            else if (type == GhostType.Phantom) { skin = new Color(0.76f, 0.84f, 0.88f, 1f); cloth = new Color(0.35f, 0.42f, 0.48f, 1f); }

            bodyMat = GeometryFactory.Lit("TLH_GhostSkin_" + type, skin, 0f, 0.32f);
            shroudMat = GeometryFactory.Lit("TLH_GhostCloth_" + type, cloth, 0f, 0.12f);
            eyeMat = GeometryFactory.Lit("TLH_GhostEyes_" + type, accent, 0f, 0.6f, accent * 3.5f);

            bool crawls = definition != null && definition.Crawls;
            float heightScale = crawls ? 0.52f : (type == GhostType.Stalker ? 1.18f : 1f);
            float armLength = crawls ? 0.95f : (type == GhostType.Stalker ? 1.15f : 0.82f);

            // Torso and tattered shroud
            GameObject torso = GeometryFactory.Shape("Torso", PrimitiveType.Capsule,
                new Vector3(0, 1.08f * heightScale, 0), new Vector3(0.44f, 0.62f * heightScale, 0.28f),
                bodyMat, BodyRoot, false, 9);
            GeometryFactory.Shape("Shroud", PrimitiveType.Cylinder,
                new Vector3(0, 0.62f * heightScale, -0.02f), new Vector3(0.72f, 1.15f * heightScale, 0.62f),
                shroudMat, BodyRoot, false, 9);
            // Tattered strips hanging from the shroud
            for (int i = 0; i < 5; i++)
            {
                float ang = i * 72f * Mathf.Deg2Rad;
                Vector3 off = new Vector3(Mathf.Sin(ang) * 0.29f, 0.16f * heightScale, Mathf.Cos(ang) * 0.26f);
                GeometryFactory.Shape("Tatter_" + i, PrimitiveType.Cube, off,
                    new Vector3(0.10f, 0.55f * heightScale, 0.05f), shroudMat, BodyRoot, false, 9);
            }

            // Head and face
            Head = new GameObject("Head").transform;
            Head.SetParent(BodyRoot, false);
            Head.localPosition = new Vector3(0, 1.62f * heightScale, 0.05f);
            GeometryFactory.Shape("Skull", PrimitiveType.Sphere, Vector3.zero,
                new Vector3(0.30f, 0.36f, 0.30f), bodyMat, Head, false, 9);
            GeometryFactory.Shape("Jaw", PrimitiveType.Cube, new Vector3(0, -0.18f, 0.09f),
                new Vector3(0.17f, 0.13f, 0.14f), bodyMat, Head, false, 9);

            // Glowing sunken eyes
            GameObject eyes = new GameObject("Eyes");
            eyes.transform.SetParent(Head, false);
            eyes.transform.localPosition = new Vector3(0, 0.04f, 0.24f);
            float eyeSize = type == GhostType.Shadow ? 0.035f : 0.055f;
            GeometryFactory.Shape("EyeL", PrimitiveType.Sphere, new Vector3(-0.075f, 0, 0),
                new Vector3(eyeSize, eyeSize * 0.7f, 0.04f), eyeMat, eyes.transform, false, 9);
            GeometryFactory.Shape("EyeR", PrimitiveType.Sphere, new Vector3(0.075f, 0, 0),
                new Vector3(eyeSize, eyeSize * 0.7f, 0.04f), eyeMat, eyes.transform, false, 9);
            // Black hollow mouth
            Material darkMat = GeometryFactory.Lit("TLH_Void", new Color(0.01f, 0.01f, 0.01f));
            GeometryFactory.Shape("Mouth", PrimitiveType.Sphere, new Vector3(0, -0.11f, 0.22f),
                new Vector3(0.10f, 0.14f, 0.04f), darkMat, eyes.transform, false, 9);

            // Mimic gets a pale, almost-human face plate
            if (type == GhostType.Mimic)
            {
                GeometryFactory.Shape("FaceMask", PrimitiveType.Sphere, new Vector3(0, -0.02f, 0.16f),
                    new Vector3(0.26f, 0.30f, 0.14f), bodyMat, Head, false, 9);
            }
            // Phantom has a hollow crown halo of ghostly light
            if (type == GhostType.Phantom)
            {
                GeometryFactory.Shape("Halo", PrimitiveType.Cylinder, new Vector3(0, 0.27f, 0),
                    new Vector3(0.44f, 0.02f, 0.44f), eyeMat, Head, false, 9);
            }

            // Arms + elongated clawed fingers
            LeftArm = new GameObject("LeftArm").transform;
            LeftArm.SetParent(BodyRoot, false);
            LeftArm.localPosition = new Vector3(-0.30f * heightScale, 1.38f * heightScale, 0);
            GeometryFactory.Shape("LeftUpper", PrimitiveType.Capsule,
                new Vector3(0, -armLength * 0.5f, 0), new Vector3(0.11f, armLength * 0.55f, 0.11f), bodyMat, LeftArm, false, 9);
            GeometryFactory.Shape("LeftClaws", PrimitiveType.Cylinder,
                new Vector3(0, -armLength - 0.06f, 0.04f), new Vector3(0.14f, 0.28f, 0.14f), shroudMat, LeftArm, false, 9);

            RightArm = new GameObject("RightArm").transform;
            RightArm.SetParent(BodyRoot, false);
            RightArm.localPosition = new Vector3(0.30f * heightScale, 1.38f * heightScale, 0);
            GeometryFactory.Shape("RightUpper", PrimitiveType.Capsule,
                new Vector3(0, -armLength * 0.5f, 0), new Vector3(0.11f, armLength * 0.55f, 0.11f), bodyMat, RightArm, false, 9);
            GeometryFactory.Shape("RightClaws", PrimitiveType.Cylinder,
                new Vector3(0, -armLength - 0.06f, 0.04f), new Vector3(0.14f, 0.28f, 0.14f), shroudMat, RightArm, false, 9);

            // Legs (Crawler has bent broken limbs jutting backward)
            LeftLeg = new GameObject("LeftLeg").transform;
            LeftLeg.SetParent(BodyRoot, false);
            LeftLeg.localPosition = new Vector3(-0.14f, 0.58f * heightScale, crawls ? -0.25f : 0);
            GeometryFactory.Shape("LeftShin", PrimitiveType.Capsule,
                new Vector3(0, -0.28f * heightScale, crawls ? -0.22f : 0), new Vector3(0.12f, 0.52f * heightScale, 0.12f), bodyMat, LeftLeg, false, 9);

            RightLeg = new GameObject("RightLeg").transform;
            RightLeg.SetParent(BodyRoot, false);
            RightLeg.localPosition = new Vector3(0.14f, 0.58f * heightScale, crawls ? -0.25f : 0);
            GeometryFactory.Shape("RightShin", PrimitiveType.Capsule,
                new Vector3(0, -0.28f * heightScale, crawls ? -0.22f : 0), new Vector3(0.12f, 0.52f * heightScale, 0.12f), bodyMat, RightLeg, false, 9);

            if (crawls)
            {
                BodyRoot.localRotation = Quaternion.Euler(-38f, 0f, 0f);
                BodyRoot.localPosition = new Vector3(0, 0.22f, 0);
            }

            // Cheap no-shadow point aura; disabled on Low tier by QualityController
            GameObject auraGo = new GameObject("GhostAura");
            auraGo.transform.SetParent(BodyRoot, false);
            auraGo.transform.localPosition = new Vector3(0, 1.2f * heightScale, 0.3f);
            AuraLight = auraGo.AddComponent<Light>();
            AuraLight.type = LightType.Point;
            AuraLight.color = accent;
            AuraLight.range = 3.2f;
            AuraLight.intensity = 0.45f;
            AuraLight.shadows = LightShadows.None;

            BodyRenderers = BodyRoot.GetComponentsInChildren<MeshRenderer>();
            EyeRenderers = eyes.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < BodyRenderers.Length; i++) BodyRenderers[i].castShadows = CastShadows;
        }

        private void Update()
        {
            if (controller == null) controller = GetComponent<GhostController>();
            bool visible = controller == null ? true : controller.IsVisible.Value;
            float targetAlpha = visible ? 1f : 0f;
            fadeAlpha = Mathf.MoveTowards(fadeAlpha, targetAlpha, Time.deltaTime * 4.5f);
            if (BodyRoot != null) BodyRoot.gameObject.SetActive(fadeAlpha > 0.02f);

            if (BodyRoot == null || fadeAlpha <= 0.02f) return;

            bool chasing = controller != null && controller.StateValue.Value == (int)GhostAIState.Chase;
            bool ambushing = controller != null && (controller.StateValue.Value == (int)GhostAIState.Ambush ||
                                                    controller.StateValue.Value == (int)GhostAIState.Jumpscare);
            bobPhase += Time.deltaTime * (chasing ? 7.5f : 2.6f);
            float bob = Mathf.Sin(bobPhase) * (definition != null && definition.Floats ? 0.09f : 0.025f);
            Vector3 basePos = definition != null && definition.Crawls ? new Vector3(0, 0.22f, 0) : Vector3.zero;
            BodyRoot.localPosition = basePos + Vector3.up * bob;

            float swing = Mathf.Sin(bobPhase * 0.85f) * (chasing ? 26f : 10f);
            if (LeftArm != null) LeftArm.localEulerAngles = new Vector3(ambushing ? -62f : swing, 0f, -8f);
            if (RightArm != null) RightArm.localEulerAngles = new Vector3(ambushing ? -62f : -swing, 0f, 8f);
            if (LeftLeg != null) LeftLeg.localEulerAngles = new Vector3(Mathf.Sin(bobPhase) * 8f, 0f, 0f);
            if (RightLeg != null) RightLeg.localEulerAngles = new Vector3(-Mathf.Sin(bobPhase) * 8f, 0f, 0f);
            if (Head != null) Head.localEulerAngles = new Vector3(chasing ? 8f : 0f, Mathf.Sin(bobPhase * 0.4f) * 9f, Mathf.Sin(bobPhase * 0.6f) * 5f);

            // Jumpscare: lunge the head/eyes toward the camera for ~0.35 seconds
            if (jumpscareFlash > 0f)
            {
                jumpscareFlash -= Time.deltaTime;
                float punch = Mathf.Clamp01(jumpscareFlash / 0.35f);
                BodyRoot.localScale = Vector3.one * (1f + punch * 0.35f);
                if (Head != null) Head.localPosition += Vector3.forward * (punch * 0.25f * Time.deltaTime * 30f);
            }
            else
            {
                BodyRoot.localScale = Vector3.Lerp(BodyRoot.localScale, Vector3.one, Mathf.Clamp01(Time.deltaTime * 8f));
            }

            float eyeIntensity = chasing || ambushing ? 5.5f : 1.6f;
            if (eyeMat != null) eyeMat.SetColor("_EmissionColor", (definition != null ? definition.AccentColor : Color.red) * eyeIntensity);
            if (AuraLight != null) AuraLight.intensity = (chasing ? 0.95f : 0.42f) * fadeAlpha;
            if (bodyMat != null) bodyMat.SetFloat("_Alpha", fadeAlpha);
            if (shroudMat != null) shroudMat.SetFloat("_Alpha", fadeAlpha * 0.85f);
        }

        public void PlayJumpscare()
        {
            jumpscareFlash = 0.38f;
        }

        public void ApplyQuality(QualityTier tier)
        {
            if (AuraLight != null) AuraLight.enabled = tier != QualityTier.Low;
            if (BodyRenderers == null) return;
            for (int i = 0; i < BodyRenderers.Length; i++)
            {
                if (BodyRenderers[i] != null) BodyRenderers[i].castShadows = CastShadows && tier == QualityTier.High;
            }
        }
    }
}
