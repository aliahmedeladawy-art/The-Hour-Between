using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace Elnemr
{
    /// <summary>Place the linked Starter Assets prefab with overrides local to this level.</summary>
    public static class HourRigBuilder
    {
        const string Actions = "Assets/Elnemr_Env/Rig/PomanderControls.asset";

        // Keep the team's input asset intact. Give both hands independent Select actions,
        // accepting grip or trigger, while retaining the starter tracking and locomotion maps.
        static InputActionAsset MakeControls()
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Actions);
            if (controls) return controls;
            if (!AssetDatabase.IsValidFolder("Assets/Elnemr_Env/Rig"))
                AssetDatabase.CreateFolder("Assets/Elnemr_Env", "Rig");
            controls = ScriptableObject.CreateInstance<InputActionAsset>();
            controls.name = "PomanderControls";
            var map = controls.AddActionMap("Timepiece");
            var travel = map.AddAction("Travel", InputActionType.Button);
            foreach (string side in new[] { "Left", "Right" })
            {
                string controller = "<XRController>{" + side + "Hand}/";
                var select = map.AddAction(side + " Select", InputActionType.Button);
                select.AddBinding(controller + "{GripButton}");
                select.AddBinding(controller + "{TriggerButton}");
                var amount = map.AddAction(side + " Amount", InputActionType.Value);
                amount.AddBinding(controller + "{Grip}");
                amount.AddBinding(controller + "{Trigger}");
                travel.AddBinding(controller + "primaryButton");
            }
            AssetDatabase.CreateAsset(controls, Actions);
            foreach (var action in map.actions)
            {
                var reference = InputActionReference.Create(action);
                reference.name = action.name;
                AssetDatabase.AddObjectToAsset(reference, controls);
            }
            AssetDatabase.SaveAssetIfDirty(controls);
            return controls;
        }

        static void Apply(Component component, Action<SerializedObject> change)
        {
            var target = new SerializedObject(component);
            change(target);
            target.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }

        static Image AddComfortScreen(Camera head)
        {
            var go = new GameObject("Head clearance fade", typeof(RectTransform), typeof(Canvas), typeof(Image));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = head;
            canvas.sortingOrder = short.MaxValue;
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(head.transform, false);
            rect.sizeDelta = new Vector2(1, 1);
            rect.localPosition = Vector3.forward * .055f;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = Color.clear;
            image.enabled = false;
            return image;
        }

        public static HourRig Build(Vector3 floorPosition, Quaternion rotation)
        {
            var actions = MakeControls();
            var refs = AssetDatabase.LoadAllAssetsAtPath(Actions).OfType<InputActionReference>()
                .ToDictionary(a => a.action.name);
            string prefabPath = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/XRI" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith("/XR Origin (XR Rig).prefab", StringComparison.Ordinal));
            if (!Object.FindAnyObjectByType<XRInteractionManager>())
                new GameObject("Hour | XR Interaction Manager", typeof(XRInteractionManager));
            if (!Object.FindAnyObjectByType<EventSystem>())
                new GameObject("Hour | Event System", typeof(EventSystem), typeof(XRUIInputModule));

            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
            root.transform.SetPositionAndRotation(floorPosition, rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
            var rig = root.AddComponent<HourRig>();
            rig.head = root.transform.Find("Camera Offset/Main Camera").GetComponent<Camera>();
            rig.head.nearClipPlane = .04f;
            rig.head.farClipPlane = 65f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.head);
            rig.comfortFade = AddComfortScreen(rig.head);
            rig.travel = refs["Travel"];
            var body = rig.body = root.GetComponent<CharacterController>();
            body.radius = .19f;
            body.skinWidth = .02f;
            body.minMoveDistance = 0;
            body.height = rig.desktopEyeHeight + .10f;
            body.center = Vector3.up * (body.height * .5f + body.skinWidth);
            body.stepOffset = .12f;
            body.slopeLimit = 40;
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);

            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!component) continue;
                switch (component.GetType().Name)
                {
                    case "XROrigin":
                        Apply(component, so => {
                            so.FindProperty("m_RequestedTrackingOriginMode").intValue = 2; // Floor
                            so.FindProperty("m_CameraYOffset").floatValue = rig.desktopEyeHeight;
                        });
                        break;
                    case "InputActionManager":
                        Apply(component, so => {
                            var assets = so.FindProperty("m_ActionAssets");
                            int index = assets.arraySize;
                            assets.arraySize++;
                            assets.GetArrayElementAtIndex(index).objectReferenceValue = actions;
                        });
                        break;
                    case "NearFarInteractor":
                        Apply(component, so => {
                            string side = so.FindProperty("m_Handedness").intValue == 1 ? "Left" : "Right";
                            var input = so.FindProperty("m_SelectInput");
                            input.FindPropertyRelative("m_InputActionReferencePerformed").objectReferenceValue = refs[side + " Select"];
                            input.FindPropertyRelative("m_InputActionReferenceValue").objectReferenceValue = refs[side + " Amount"];
                            so.FindProperty("m_FarAttachMode").intValue = 0; // Pull objects to the hand
                        });
                        break;
                    case "CurveInteractionCaster":
                        Apply(component, so => {
                            so.FindProperty("m_HitDetectionType").intValue = 2; // Cone + curved line visual
                            so.FindProperty("m_ConeCastAngle").floatValue = 3.4f;
                            so.FindProperty("m_CastDistance").floatValue = 4f;
                        });
                        break;
                    case "SimpleHapticFeedback":
                        Apply(component, so => {
                            so.FindProperty("m_PlaySelectExited").boolValue = true;
                            so.FindProperty("m_SelectExitedData.m_Amplitude").floatValue = .17f;
                            so.FindProperty("m_SelectExitedData.m_Duration").floatValue = .045f;
                        });
                        break;
                    case "InteractionAttachController":
                        Apply(component, so => so.FindProperty("m_UseManipulationInput").boolValue = false);
                        break;
                    case "ControllerInputActionManager":
                        Apply(component, so => {
                            so.FindProperty("m_TeleportMode").objectReferenceValue = null;
                            so.FindProperty("m_TeleportModeCancel").objectReferenceValue = null;
                        });
                        break;
                    case "TeleportationProvider":
                    case "JumpProvider":
                        // Continuous collision-aware motion only. A/X are reserved for the watch.
                        component.enabled = false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                        break;
                    case "DynamicMoveProvider":
                        Apply(component, so => so.FindProperty("m_MoveSpeed").floatValue = rig.walkSpeed);
                        break;
                    case "SnapTurnProvider":
                        Apply(component, so => so.FindProperty("m_TurnAmount").floatValue = 30f);
                        break;
                }
            }
            GripSetup.Apply(rig);
            EditorUtility.SetDirty(rig);
            return rig;
        }
    }
}
