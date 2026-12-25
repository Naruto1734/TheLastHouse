using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheLastHouse.Network;
using TheLastHouse.Player;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Mobile HUD touch button with icon, hold/toggle/one-shot behavior and active-state tint.
    /// Wires directly into MobileInputController, GlobalVoiceChat or GameEvents.
    /// </summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum ActionKind { Run, Crouch, Flashlight, Interact, Pause, Microphone, Inventory }
        public enum Mode { Hold, Toggle, OneShot }

        public ActionKind Action = ActionKind.Interact;
        public Mode Behavior = Mode.OneShot;
        public Image IconImage;
        public Image Background;
        public Color IdleTint = UITheme.Text;
        public Color ActiveTint = UITheme.Red;

        private bool active;
        private FlashlightController flashlight;
        private GlobalVoiceChat voice;

        public void Configure(ActionKind action, Mode mode, string iconId, Image icon, Image bg)
        {
            Action = action;
            Behavior = mode;
            IconImage = icon;
            Background = bg;
            if (icon != null) icon.sprite = UITheme.Icon(iconId);
            SetVisual(false);
        }

        public void OnPointerDown(PointerEventData data)
        {
            MobileInputController input = MobileInputController.Instance;
            if (Behavior == Mode.Hold)
            {
                active = true;
                SetVisual(true);
                if (Action == ActionKind.Run && input != null) input.SetRun(true);
                return;
            }
            if (Behavior == Mode.Toggle)
            {
                active = !active;
                SetVisual(active);
                if (Action == ActionKind.Crouch && input != null) input.ToggleCrouch();
                else if (Action == ActionKind.Flashlight)
                {
                    if (input != null) input.RequestFlashlight();
                }
                else if (Action == ActionKind.Microphone)
                {
                    voice = FindLocalVoice();
                    if (voice != null) voice.ToggleMute();
                    active = voice != null && voice.Muted;
                    SetVisual(active);
                }
                return;
            }
            // One-shot
            SetVisual(true);
            if (Action == ActionKind.Interact && input != null) input.RequestInteract();
            else if (Action == ActionKind.Pause && input != null) input.RequestPause();
            else if (Action == ActionKind.Inventory) InventoryUI.ToggleInstance();
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (Behavior == Mode.Hold)
            {
                active = false;
                SetVisual(false);
                if (Action == ActionKind.Run && MobileInputController.Instance != null)
                    MobileInputController.Instance.SetRun(false);
            }
            else if (Behavior == Mode.OneShot)
            {
                SetVisual(active);
            }
        }

        private void SetVisual(bool on)
        {
            if (IconImage != null) IconImage.color = on ? ActiveTint : IdleTint;
            if (Background != null) Background.color = on
                ? new Color(UITheme.Red.r, UITheme.Red.g, UITheme.Red.b, 0.6f)
                : UITheme.PanelTransparent;
        }

        private static GlobalVoiceChat FindLocalVoice()
        {
            GlobalVoiceChat[] all = FindObjectsByType<GlobalVoiceChat>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].IsOwner) return all[i];
            }
            return null;
        }
    }
}
