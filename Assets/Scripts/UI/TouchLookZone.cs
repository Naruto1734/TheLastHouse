using UnityEngine;
using TheLastHouse.Player;
using UnityEngine.EventSystems;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Full-screen transparent look pad placed behind all HUD buttons and the joystick.
    /// Drag anywhere on the right side (or unused screen) to rotate the first-person camera.
    /// </summary>
    public class TouchLookZone : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        public float SensitivityMultiplier = 1f;
        private int activePointer = -1;

        public void OnPointerDown(PointerEventData data)
        {
            if (activePointer == -1) activePointer = data.pointerId;
        }

        public void OnDrag(PointerEventData data)
        {
            if (activePointer != -1 && activePointer != data.pointerId) return;
            if (MobileInputController.Instance != null)
            {
                MobileInputController.Instance.AddLookDelta(data.delta * SensitivityMultiplier);
            }
        }
    }
}
