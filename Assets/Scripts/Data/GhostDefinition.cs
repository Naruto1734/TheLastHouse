using UnityEngine;

namespace TheLastHouse.Data
{
    /// <summary>
    /// ScriptableObject describing one of the five unique ghosts.
    /// Create five assets via Assets > Create > THE LAST HOUSE > Ghost Definition,
    /// or call CreateDefaults() to get a fully configured runtime set.
    /// </summary>
    [CreateAssetMenu(fileName = "GhostDefinition", menuName = "THE LAST HOUSE/Ghost Definition")]
    public class GhostDefinition : ScriptableObject
    {
        public GhostType Type;
        public string DisplayName;
        [TextArea(2, 5)] public string Description;

        public Sprite Portrait;
        public GameObject Prefab;

        [Header("Movement")]
        public float PatrolSpeed = 1.15f;
        public float ChaseSpeed = 2.65f;
        public float TurnSpeed = 4f;

        [Header("Senses")]
        public float SightRange = 13f;
        public float SightAngle = 110f;
        public float HearingRange = 16f;
        public float LightAttractionRange = 19f;

        [Header("Combat")]
        public float JumpscareRange = 1.65f;
        public float AttackCooldown = 6f;
        public float Damage = 42f;
        public float HideDuration = 4f;
        public float VanishCooldown = 14f;

        [Header("Identity")]
        public Color AccentColor = new Color(0.72f, 0.08f, 0.10f, 1f);
        public bool CanPhaseThroughDoors = false;
        public bool CanMimicVoice = false;
        public bool Teleports = false;
        public bool Crawls = false;
        public bool Floats = true;

        [Header("Audio")]
        public AudioClip AmbienceLoop;
        public AudioClip JumpscareStinger;
        public AudioClip WhisperClip;

        /// <summary>Factory defaults for all five ghosts, used when SO assets are not assigned.</summary>
        public static GhostDefinition[] CreateDefaults()
        {
            GhostDefinition[] list = new GhostDefinition[5];

            list[0] = Build(GhostType.Stalker, "THE STALKER",
                "Tall and patient. It listens for your flashlight click, remembers where you hid, and never stops walking.",
                1.25f, 2.95f, 14f, 115f, 18f, 20f, 1.75f, 5.5f, 44f, 3.5f, 16f,
                new Color(0.74f, 0.09f, 0.11f, 1f), false, false, false, false, true);

            list[1] = Build(GhostType.Shadow, "THE SHADOW",
                "No face, no footsteps. It slips between rooms and vanishes when you shine light directly on it.",
                1.05f, 2.55f, 17f, 140f, 11f, 24f, 1.55f, 7f, 38f, 5f, 10f,
                new Color(0.30f, 0.32f, 0.42f, 1f), true, false, true, false, true);

            list[2] = Build(GhostType.Crawler, "THE CRAWLER",
                "It moves on broken limbs through the tunnel vents and under the playground structures. Low to the floor, fast, and blind to light.",
                1.75f, 3.35f, 8f, 150f, 21f, 8f, 1.35f, 4.5f, 36f, 2.5f, 18f,
                new Color(0.55f, 0.16f, 0.13f, 1f), false, false, false, true, false);

            list[3] = Build(GhostType.Mimic, "THE MIMIC",
                "It wears the voice of a friend and calls from behind locked doors. Trust the room code, not the voice.",
                1.20f, 2.75f, 12f, 100f, 19f, 22f, 1.65f, 6.5f, 40f, 4.5f, 13f,
                new Color(0.76f, 0.22f, 0.18f, 1f), false, true, false, false, false);

            list[4] = Build(GhostType.Phantom, "THE PHANTOM",
                "A cold, drifting apparition bound to the third floor. It appears without warning, drains your light, and fades into the walls.",
                0.95f, 2.45f, 15f, 160f, 14f, 26f, 1.70f, 8f, 34f, 5.5f, 9f,
                new Color(0.58f, 0.72f, 0.80f, 1f), true, false, true, false, true);

            return list;
        }

        private static GhostDefinition Build(
            GhostType type, string name, string desc,
            float patrol, float chase, float sight, float angle, float hearing, float lightRange,
            float jumpscare, float cooldown, float damage, float hide, float vanish,
            Color accent, bool phase, bool mimic, bool teleport, bool crawl, bool floatGhost)
        {
            GhostDefinition g = ScriptableObject.CreateInstance<GhostDefinition>();
            g.Type = type;
            g.DisplayName = name;
            g.Description = desc;
            g.PatrolSpeed = patrol;
            g.ChaseSpeed = chase;
            g.SightRange = sight;
            g.SightAngle = angle;
            g.HearingRange = hearing;
            g.LightAttractionRange = lightRange;
            g.JumpscareRange = jumpscare;
            g.AttackCooldown = cooldown;
            g.Damage = damage;
            g.HideDuration = hide;
            g.VanishCooldown = vanish;
            g.AccentColor = accent;
            g.CanPhaseThroughDoors = phase;
            g.CanMimicVoice = mimic;
            g.Teleports = teleport;
            g.Crawls = crawl;
            g.Floats = floatGhost;
            return g;
        }

        public static GhostDefinition Find(GhostType type, GhostDefinition[] library)
        {
            if (library == null || library.Length == 0) library = CreateDefaults();
            for (int i = 0; i < library.Length; i++)
            {
                if (library[i] != null && library[i].Type == type) return library[i];
            }
            return CreateDefaults()[(int)type];
        }
    }
}
