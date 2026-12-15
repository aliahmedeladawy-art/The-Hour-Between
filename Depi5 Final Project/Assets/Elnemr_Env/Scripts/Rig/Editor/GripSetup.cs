using UnityEditor;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Elnemr
{
    public static class GripSetup
    {
        // These changes are local overrides on the room's XR Origin instance.
        public static void Apply(HourRig rig)
        {
            foreach (var hand in rig.GetComponentsInChildren<NearFarInteractor>(true))
            {
                hand.keepSelectedTargetValid = true;
                hand.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.State;
                if (!hand.TryGetComponent<ToggleGrab>(out _))
                    hand.gameObject.AddComponent<ToggleGrab>();
                if (PrefabUtility.IsPartOfPrefabInstance(hand))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(hand);
                EditorUtility.SetDirty(hand);
            }
        }
    }
}
