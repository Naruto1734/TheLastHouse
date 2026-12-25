using UnityEngine;

namespace TheLastHouse.World
{
    /// <summary>Cheap flickering practical light. Only a few of these should cast shadows on mobile.</summary>
    public class FlickeringLight : MonoBehaviour
    {
        public Light Target;
        public float BaseIntensity = 1.2f;
        public float FlickerAmount = 0.55f;
        public float Frequency = 7f;
        public bool BlackoutChance = true;

        private float seed;

        private void Awake()
        {
            if (Target == null) Target = GetComponent<Light>();
            seed = transform.position.x * 3.1f + transform.position.z * 1.7f;
        }

        private void Update()
        {
            if (Target == null) return;
            float n = Mathf.Sin((Time.time + seed) * Frequency) * 0.5f + Mathf.Sin((Time.time + seed) * Frequency * 2.31f) * 0.5f;
            float f = 1f - FlickerAmount * Mathf.Clamp01(n * 0.5f + 0.5f);
            if (BlackoutChance && Mathf.Sin((Time.time + seed) * 0.73f) > 0.965f) f = 0.06f;
            Target.intensity = BaseIntensity * f;
        }
    }
}
