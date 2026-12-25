using UnityEngine;
using TheLastHouse.Data;

namespace TheLastHouse.Player
{
    /// <summary>
    /// Single input hub for touch controls and desktop keyboard/mouse fallback.
    /// UI joystick and touch buttons push into this component; FirstPersonController reads it.
    /// </summary>
    [DisallowMultipleComponent]
    public class MobileInputController : MonoBehaviour
    {
        [Header("Desktop Fallback")]
        public bool EnableDesktopInput = true;
        public float LookSensitivityTouch = 0.0036f;
        public float LookSensitivityMouse = 0.14f;
        public bool InvertLookY = false;

        [Header("Runtime State")]
        public Vector2 MoveInput;
        public Vector2 LookDelta;
        public bool RunHeld;
        public bool TouchRunHeld;
        public bool CrouchToggled;
        public bool FlashlightRequested;
        public bool InteractRequested;
        public bool PauseRequested;

        public static MobileInputController Instance;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            // Consume one-shot UI requests after gameplay reads them in LateUpdate-free order.
            if (EnableDesktopInput && !Application.isMobilePlatform)
            {
                float h = 0f, v = 0f;
                if (Input.GetKey("d") || Input.GetKey("D")) h += 1f;
                if (Input.GetKey("a") || Input.GetKey("A")) h -= 1f;
                if (Input.GetKey("w") || Input.GetKey("W")) v += 1f;
                if (Input.GetKey("s") || Input.GetKey("S")) v -= 1f;
                Vector2 keyboard = new Vector2(h, v);
                if (keyboard.sqrMagnitude > 0.01f) MoveInput = Vector2.ClampMagnitude(keyboard, 1f);
                LookDelta += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * LookSensitivityMouse;
                bool shift = Input.GetKey("Left Shift") || Input.GetKey("Right Shift");
                RunHeld = shift || TouchRunHeld;
                if (Input.GetKeyDown("c") || Input.GetKeyDown("C")) CrouchToggled = !CrouchToggled;
                if (Input.GetKeyDown("f") || Input.GetKeyDown("F")) FlashlightRequested = true;
                if (Input.GetKeyDown("e") || Input.GetKeyDown("E")) InteractRequested = true;
                if (Input.GetKeyDown("Escape")) PauseRequested = true;
                Cursor.visible = false;
            }
        }

        public void SetMoveVector(Vector2 direction)
        {
            MoveInput = Vector2.ClampMagnitude(direction, 1f);
        }

        public void AddLookDelta(Vector2 pixels)
        {
            float y = InvertLookY ? -pixels.y : pixels.y;
            LookDelta += new Vector2(pixels.x * LookSensitivityTouch, y * LookSensitivityTouch);
        }

        public void SetRun(bool held)
        {
            TouchRunHeld = held;
            RunHeld = held;
        }

        public void ToggleCrouch()
        {
            CrouchToggled = !CrouchToggled;
        }

        public void RequestFlashlight()
        {
            FlashlightRequested = true;
        }

        public void RequestInteract()
        {
            InteractRequested = true;
        }

        public void RequestPause()
        {
            PauseRequested = true;
        }

        public void ClearLook()
        {
            LookDelta = Vector2.zero;
        }

        public void ClearFrameRequests()
        {
            FlashlightRequested = false;
            InteractRequested = false;
            PauseRequested = false;
        }
    }
}
