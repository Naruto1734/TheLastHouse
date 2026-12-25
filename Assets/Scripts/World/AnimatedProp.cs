using UnityEngine;

namespace TheLastHouse.World
{
    /// <summary>
    /// Lightweight animated 3D playground prop (swing, merry-go-round, seesaw).
    /// Driven by transform physics-style pendulum math instead of expensive ragdolls.
    /// </summary>
    public class AnimatedProp : MonoBehaviour
    {
        public enum MotionKind { Swing, Spin, Seesaw }
        public MotionKind Motion = MotionKind.Swing;
        public float Amplitude = 22f;
        public float Speed = 0.9f;
        public float PhaseOffset;

        private Vector3 baseEuler;

        private void Awake()
        {
            baseEuler = transform.localEulerAngles;
        }

        private void Update()
        {
            float t = Time.time * Speed + PhaseOffset;
            if (Motion == MotionKind.Swing)
            {
                Vector3 e = baseEuler;
                e.x = Mathf.Sin(t) * Amplitude;
                transform.localEulerAngles = e;
            }
            else if (Motion == MotionKind.Spin)
            {
                Vector3 e = baseEuler;
                e.y += Amplitude * Time.deltaTime;
                transform.localEulerAngles = e;
            }
            else
            {
                Vector3 e = baseEuler;
                e.z = Mathf.Sin(t) * Amplitude;
                transform.localEulerAngles = e;
            }
        }
    }
}
