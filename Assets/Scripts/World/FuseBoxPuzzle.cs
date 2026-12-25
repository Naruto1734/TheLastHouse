using UnityEngine;
using TheLastHouse.Data;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.World
{
    /// <summary>
    /// Fuse-box puzzle in the basement: insert 2 fuses to restore escape gate power.
    /// Visual status lamps are driven by the replicated puzzle mask.
    /// </summary>
    public class FuseBoxPuzzle : MonoBehaviour, IInteractable
    {
        public int PuzzleId = 0;
        public Renderer[] StatusLamps;
        public Color OffColor = new Color(0.12f, 0.12f, 0.12f, 1f);
        public Color OnColor = new Color(1f, 0.22f, 0.16f, 1f);

        private WorldStateNetwork World { get { return WorldStateNetwork.Instance; } }
        private PlayerNetworkState localVitals;

        private void Update()
        {
            if (World == null) return;
            bool solved = World.IsPuzzleSolved(PuzzleId);
            if (StatusLamps != null)
            {
                for (int i = 0; i < StatusLamps.Length; i++)
                {
                    if (StatusLamps[i] == null) continue;
                    Material mat = StatusLamps[i].material;
                    if (mat != null) mat.color = solved ? OnColor : OffColor;
                }
            }
        }

        public string Prompt
        {
            get
            {
                if (World != null && World.IsPuzzleSolved(PuzzleId)) return "FUSE BOX ONLINE";
                int held = localVitals != null ? localVitals.FusesHeld.Value : 0;
                return "INSERT FUSES (" + held + "/2)";
            }
        }

        public bool CanInteract(GameObject player)
        {
            localVitals = player.GetComponent<PlayerNetworkState>();
            return World != null && !World.IsPuzzleSolved(PuzzleId);
        }

        public void Interact(GameObject player)
        {
            if (World == null) return;
            localVitals = player.GetComponent<PlayerNetworkState>();
            World.RequestSolveFuseBoxServerRpc(PuzzleId);
        }
    }
}
