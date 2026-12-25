using UnityEngine;
using TheLastHouse.Data;
using TheLastHouse.Player;

namespace TheLastHouse.World
{
    /// <summary>
    /// Playground escape gate. Requires restored fuse power AND all 5 living players
    /// standing within the gate zone on the server before the team escapes together.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class EscapeGate : MonoBehaviour, IInteractable
    {
        public float GateZoneRadius = 6.5f;
        public Renderer GateLight;
        public Color LockedColor = new Color(0.7f, 0.06f, 0.06f, 1f);
        public Color PoweredColor = new Color(0.2f, 0.95f, 0.35f, 1f);

        private WorldStateNetwork World { get { return WorldStateNetwork.Instance; } }
        private bool gatePositionReported;

        private void Update()
        {
            if (World == null) return;
            if (World.IsServer && !gatePositionReported)
            {
                World.ReportGatePositionServerRpc(transform.position);
                gatePositionReported = true;
            }
            if (GateLight == null || GateLight.material == null) return;
            GateLight.material.color = World.FusePowered.Value ? PoweredColor : LockedColor;
        }

        public string Prompt
        {
            get
            {
                if (World == null) return "ESCAPE GATE";
                return World.FusePowered.Value ? "ESCAPE TOGETHER (ALL 5)" : "GATE LOCKED - NO POWER";
            }
        }

        public bool CanInteract(GameObject player)
        {
            return World != null;
        }

        public void Interact(GameObject player)
        {
            if (World == null) return;
            World.RequestTeamEscapeServerRpc();
        }
    }
}
