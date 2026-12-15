using UnityEngine;
using Keyboard = UnityEngine.InputSystem.Keyboard;
using UnityEngine.UI;
using UnityEngine.XR;

namespace Elnemr
{
    /// <summary>Readable world-space cards in the player's view. All inputs pass through to the room.</summary>
    public sealed class HourUI : MonoBehaviour
    {
        public CanvasGroup controls, notice, prompt;
        public Text noticeText, promptText;
        public Image transition;
        [Min(1f)] public float guideSeconds = 12f;

        float guideUntil, messageUntil, flashUntil;
        bool promptVisible, guideWasPressed;
        Vector3 rest;
        Color glow;

        void Awake()
        {
            rest = notice.transform.localPosition;
            guideUntil = Time.unscaledTime + guideSeconds;
        }

        public void Show(string message, float duration = 4f)
        {
            guideUntil = 0;
            noticeText.text = message ?? string.Empty;
            messageUntil = string.IsNullOrEmpty(message) ? 0f : Time.unscaledTime + duration;
        }

        public void Prompt(string message)
        {
            promptVisible = !string.IsNullOrWhiteSpace(message);
            if (promptVisible && message != promptText.text) promptText.text = message;
        }

        public void Flash(bool past)
        {
            glow = past ? new Color(1f, .66f, .28f) : new Color(.48f, .76f, 1f);
            flashUntil = Time.unscaledTime + .54f;
            Show(past ? "PAST   /   500 years earlier" : "PRESENT   /   500 years later", 2.2f);
        }

        static bool Held(UnityEngine.XR.InputDevice hand, InputFeatureUsage<bool> feature)
            => hand.isValid && hand.TryGetFeatureValue(feature, out var down) && down;

        static bool Acting(UnityEngine.XR.InputDevice hand)
            => Held(hand, CommonUsages.gripButton) || Held(hand, CommonUsages.triggerButton)
                || Held(hand, CommonUsages.primaryButton);

        static void Fade(CanvasGroup group, bool show)
        {
            float target = show ? 1f : 0f;
            if (group.alpha == target) return;
            if (show && !group.gameObject.activeSelf) group.gameObject.SetActive(true);
            group.alpha = Mathf.MoveTowards(group.alpha, target, 7f * Time.unscaledDeltaTime);
            if (group.alpha <= 0f) group.gameObject.SetActive(false);
        }

        void Update()
        {
            float time = Time.unscaledTime;
            var keyboard = Keyboard.current;
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool guideButton = Held(right, CommonUsages.secondaryButton);
            if ((guideButton && !guideWasPressed) || (keyboard != null && keyboard.hKey.wasPressedThisFrame))
                guideUntil = guideUntil > time ? 0f : time + guideSeconds;
            else if (guideUntil > time && ((keyboard != null && keyboard.eKey.wasPressedThisFrame)
                     || Acting(right) || Acting(InputDevices.GetDeviceAtXRNode(XRNode.LeftHand))))
                guideUntil = 0;
            guideWasPressed = guideButton;

            Fade(controls, time < guideUntil);
            Fade(notice, time >= guideUntil && time < messageUntil);
            Fade(prompt, time >= guideUntil && time >= messageUntil && promptVisible);
            if (notice.alpha > 0f)
                notice.transform.localPosition = rest + Vector3.down * ((1f - notice.alpha) * 18f);
            if (flashUntil <= time)
            {
                if (transition.enabled) transition.enabled = false;
                return;
            }
            transition.enabled = true;
            glow.a = .32f * Mathf.SmoothStep(0f, 1f, (flashUntil - time) / .54f);
            transition.color = glow;
        }
    }
}
