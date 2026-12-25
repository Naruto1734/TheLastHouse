using UnityEngine;
using TheLastHouse.Player;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Transparent bottom-left mobile joystick. Drives MobileInputController.MoveInput
    /// with an analog normalized vector. Uses uGUI pointer events for multi-touch safety.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [Header("Visuals")]
        public RectTransform BaseArea;
        public RectTransform Knob;
        public float KnobRadius = 72f;
        public float DeadZone = 0.08f;

        private int activePointer = -1;
        private Vector2 center;

        private void Awake()
        {
            if (BaseArea == null) BaseArea = (RectTransform)transform;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (activePointer != -1) return;
            activePointer = data.pointerId;
            UpdateStick(data.position);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (activePointer != -1 && activePointer != data.pointerId) return;
            activePointer = data.pointerId;
            UpdateStick(data.position);
        }

        public void OnDrag(PointerEventData data)
        {
            if (activePointer != data.pointerId) return;
            UpdateStick(data.position);
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (activePointer != data.pointerId) return;
            ResetStick();
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (activePointer != data.pointerId) return;
            ResetStick();
        }

        private void UpdateStick(Vector2 screenPos)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(BaseArea, screenPos, null, out local);
            Vector2 delta = local - BaseArea.anchoredPosition;
            float max = Mathf.Max(1f, KnobRadius);
            if (delta.magnitude > max) delta = delta.normalized * max;
            Vector2 normalized = delta * (1f / max);
            if (normalized.magnitude < DeadZone) normalized = Vector2.zero;

            if (Knob != null) Knob.anchoredPosition = delta;
            if (MobileInputController.Instance != null) MobileInputController.Instance.SetMoveVector(normalized);
        }

        private void ResetStick()
        {
            activePointer = -1;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
            if (MobileInputController.Instance != null) MobileInputController.Instance.SetMoveVector(Vector2.zero);
        }
    }
}
