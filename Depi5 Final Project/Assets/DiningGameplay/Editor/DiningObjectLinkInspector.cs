using HoursBetween;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DiningObjectLink))]
public sealed class DiningObjectLinkInspector : Editor
{
    Editor details;
    void OnDisable() => DestroyImmediate(details);

    public override void OnInspectorGUI()
    {
        var item = ((DiningObjectLink)target).sceneObject;
        if (!item) { DrawDefaultInspector(); return; }
        if (GUILayout.Button("Select object and physics components"))
            Selection.activeGameObject = item.gameObject;
        CreateCachedEditor(item, null, ref details);
        details.OnInspectorGUI();
        foreach (var component in item.GetComponents<Component>())
        {
            if (component is Transform || component is DiningTarget || !component) continue;
            EditorGUILayout.ObjectField(component.GetType().Name, component, typeof(Component), true);
        }
    }
}
