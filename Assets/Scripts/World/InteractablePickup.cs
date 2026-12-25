using UnityEngine;
using TheLastHouse.Data;
using TheLastHouse.Player;

namespace TheLastHouse.World
{
    /// <summary>
    /// Collectible key, fuse or battery. Pickup state is replicated via WorldStateNetwork bitmask.
    /// Includes a subtle floating/hover animation rendered in 3D.
    /// </summary>
    public class InteractablePickup : MonoBehaviour, IInteractable
    {
        public int PickupId;
        public InteractableKind Kind = InteractableKind.Key;
        public string ItemLabel = "Mansion Key";
        public float HoverAmplitude = 0.045f;
        public float HoverSpeed = 1.8f;
        public float SpinSpeed = 28f;

        private Vector3 basePosition;
        private Renderer[] renderers;
        private Collider col;
        private bool taken;

        private void Awake()
        {
            basePosition = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
            col = GetComponent<Collider>();
        }

        private void Update()
        {
            WorldStateNetwork world = WorldStateNetwork.Instance;
            taken = world != null && world.IsPickupTaken(PickupId);
            if (col != null) col.enabled = !taken;
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = !taken;
            if (taken) return;

            float wave = Mathf.Sin(Time.time * HoverSpeed + PickupId) * HoverAmplitude;
            transform.position = basePosition + Vector3.up * wave;
            transform.Rotate(0f, SpinSpeed * Time.deltaTime, 0f, Space.Self);
        }

        public string Prompt
        {
            get { return "TAKE " + ItemLabel.ToUpperInvariant(); }
        }

        public bool CanInteract(GameObject player)
        {
            return !taken;
        }

        public void Interact(GameObject player)
        {
            WorldStateNetwork world = WorldStateNetwork.Instance;
            if (world == null || taken) return;
            world.RequestTakePickupServerRpc(PickupId, Kind);
        }
    }
}
