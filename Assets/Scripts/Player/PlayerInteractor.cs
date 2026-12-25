using UnityEngine;
using Unity.Netcode;
using TheLastHouse.Core;
using TheLastHouse.Data;

namespace TheLastHouse.Player
{
    /// <summary>
    /// Center-screen raycast interaction for touch INTERACT button and desktop E key.
    /// Uses physics layer 8 ("Interactable") to keep raycasts cheap.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PlayerInteractor : NetworkBehaviour
    {
        [Header("Interaction")]
        public float Range = GameConfig.InteractRange;
        public int InteractableLayer = 8;
        public KeyCode DesktopInteractKey = KeyCode.E;

        private Camera cam;
        private IInteractable current;
        private string lastPrompt = "";

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            enabled = IsOwner;
        }

        private void Update()
        {
            if (!IsOwner || cam == null) return;
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            RaycastHit hit;
            IInteractable found = null;
            if (Physics.Raycast(ray, out hit, Range, 1 << InteractableLayer))
            {
                found = hit.collider.GetComponent<IInteractable>();
                if (found == null && hit.collider.transform.parent != null)
                {
                    found = hit.collider.transform.parent.GetComponent<IInteractable>();
                }
            }

            if (found != current)
            {
                current = found;
                string prompt = (current != null && current.CanInteract(gameObject)) ? current.Prompt : "";
                if (prompt != lastPrompt)
                {
                    lastPrompt = prompt;
                    GameEvents.InteractPrompt(prompt);
                }
            }
        }

        public void TryInteract()
        {
            if (!IsOwner) return;
            if (current != null && current.CanInteract(gameObject))
            {
                current.Interact(gameObject);
            }
        }
    }
}
