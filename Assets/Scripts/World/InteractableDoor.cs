using UnityEngine;
using TheLastHouse.Data;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.World
{
    /// <summary>
    /// Physics-collider door on a hinge. Visual state is driven by WorldStateNetwork door mask.
    /// Door IDs 1-3 require mansion keys (ID 1 = 1 key, IDs 2-3 = 2 keys); the rest open freely.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class InteractableDoor : MonoBehaviour, IInteractable
    {
        public int DoorId;
        public Transform HingePivot;
        public float OpenAngle = 96f;
        public float OpenSpeed = 155f;
        public Vector3 ClosedLocalEuler = Vector3.zero;
        public bool IsLocked = false;

        private float currentAngle;
        private BoxCollider doorCollider;
        private WorldStateNetwork World { get { return WorldStateNetworkRef(); } }

        private void Awake()
        {
            doorCollider = GetComponent<BoxCollider>();
            if (HingePivot == null) HingePivot = transform.parent != null ? transform.parent : transform;
        }

        public static WorldStateNetwork WorldStateNetworkRef()
        {
            return WorldStateNetwork.Instance;
        }

        public string Prompt
        {
            get
            {
                bool open = World != null && World.IsDoorOpen(DoorId);
                if (IsLocked && !open)
                {
                    GameSessionState s = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
                    int required = WorldStateNetwork.RequiredKeysForDoor(DoorId);
                    if (s == null || s.KeysFound.Value < required) return "LOCKED - NEED MANSION KEY";
                    return "UNLOCK DOOR";
                }
                return open ? "CLOSE DOOR" : "OPEN DOOR";
            }
        }

        public bool CanInteract(GameObject player)
        {
            return World != null;
        }

        public void Interact(GameObject player)
        {
            if (World == null) return;
            GameSessionState s = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.SessionState : null;
            int required = WorldStateNetwork.RequiredKeysForDoor(DoorId);
            bool hasKey = s != null && s.KeysFound.Value >= required;
            World.RequestToggleDoorServerRpc(DoorId, hasKey);
        }

        private void Update()
        {
            if (World == null) return;
            bool open = World.IsDoorOpen(DoorId);
            float target = open ? OpenAngle : 0f;
            currentAngle = Mathf.MoveTowards(currentAngle, target, OpenSpeed * Time.deltaTime);
            if (HingePivot != null)
            {
                Vector3 e = ClosedLocalEuler;
                e.y += currentAngle;
                HingePivot.localRotation = Quaternion.Euler(e);
            }
            if (doorCollider != null) doorCollider.enabled = currentAngle < 28f;
        }
    }
}
