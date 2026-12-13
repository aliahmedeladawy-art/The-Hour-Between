using UnityEditor;
using UnityEngine;
using HoursBetween;
[CustomEditor(typeof(DiningSafe))]
public sealed class DiningRoomInspector : Editor
{
    public override void OnInspectorGUI(){
        var safe=(DiningSafe)target;
        bool changed=DrawDefaultInspector();
        EditorGUILayout.LabelField("Combination",safe.Combination);
        if(!changed || Application.isPlaying)return;
        for(int i=0;i<safe.clueNumbers.Length && i<3;i++){
            var t=safe.clueNumbers[i];if(!t)continue;
            Undo.RecordObject(t,"Update engraving");t.text=safe.Combination[i].ToString();EditorUtility.SetDirty(t);
        }
    }
}
