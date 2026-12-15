using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Elnemr
{
    /// <summary>One select reader per hand. XRI owns the attachment, cancellation and release.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(NearFarInteractor))]
    public sealed class ToggleGrab : MonoBehaviour, IXRInputButtonReader
    {
        NearFarInteractor hand;
        InputAction select;
        bool pendingPress, active, began, ended;
        int sampledFrame;

        void OnEnable()
        {
            hand = GetComponent<NearFarInteractor>();
            select = hand.selectInput.inputActionReferencePerformed?.action;
            if (select == null) return;
            sampledFrame = -1;
            active = began = ended = pendingPress = false;
            hand.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.State;
            hand.selectInput.bypass = this;
            select.performed += Press;
        }

        void OnDisable()
        {
            if (select != null) select.performed -= Press;
            if (hand && ReferenceEquals(hand.selectInput.bypass, this))
                hand.selectInput.bypass = null;
        }

        // An OpenXR press may arrive during BeforeRender, after XRI sampled the hand.
        void Press(InputAction.CallbackContext context) => pendingPress = true;

        void Sample()
        {
            if (sampledFrame == Time.frameCount) return;
            sampledFrame = Time.frameCount;
            bool previous = active;
            if (!select.enabled || select.controls.Count == 0)
                active = false;
            else if (hand.hasSelection && hand.firstInteractableSelected is XRGrabInteractable)
                active = !pendingPress;
            else
                // Switches, dials and handles stay momentary. A held release button
                // cannot select anything behind a dropped object without a fresh press.
                active = pendingPress || (hand.hasSelection && select.IsPressed());

            pendingPress = false;
            began = active && !previous;
            ended = !active && previous;
        }

        bool IXRInputButtonReader.ReadIsPerformed() { Sample(); return active; }
        bool IXRInputButtonReader.ReadWasPerformedThisFrame() { Sample(); return began; }
        bool IXRInputButtonReader.ReadWasCompletedThisFrame() { Sample(); return ended; }
        float IXRInputValueReader<float>.ReadValue() { Sample(); return active ? 1f : 0f; }
        bool IXRInputValueReader<float>.TryReadValue(out float value)
        {
            Sample();
            value = active ? 1f : 0f;
            return active;
        }
    }
}
