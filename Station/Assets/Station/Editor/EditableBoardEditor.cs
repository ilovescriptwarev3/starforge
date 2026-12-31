using UnityEditor; using UnityEngine;
/// Shows a board's words and picture straight in the Inspector, with nothing to fold open.
[CustomEditor(typeof(EditableBoard)), CanEditMultipleObjects] public class EditableBoardEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (targets.Length > 1) { EditorGUILayout.HelpBox("Pick one board at a time to change its words.", MessageType.Info); return; }
        var b = (EditableBoard)target; serializedObject.Update(); var list = serializedObject.FindProperty("screens");
        for (int i = 0; i < list.arraySize; i++)
        {
            var s = list.GetArrayElementAtIndex(i); EditorGUILayout.Space(4); EditorGUILayout.LabelField(b.screens[i].name, EditorStyles.boldLabel); EditorGUILayout.PropertyField(s.FindPropertyRelative("title"), new GUIContent("Title")); EditorGUILayout.LabelField("Text   (start a line with * for orange, - for a bullet point)"); var t = s.FindPropertyRelative("text"); EditorGUI.BeginChangeCheck(); var now = EditorGUILayout.TextArea(t.stringValue, new GUIStyle(EditorStyles.textArea) { wordWrap = true }, GUILayout.MinHeight(110)); if (EditorGUI.EndChangeCheck()) t.stringValue = now;
            EditorGUILayout.PropertyField(s.FindPropertyRelative("picture"), new GUIContent("Your own picture"));
            using (new EditorGUI.DisabledScope(!b.screens[i].Edited)) if (GUILayout.Button("Back to the original")) { s.FindPropertyRelative("title").stringValue = s.FindPropertyRelative("madeTitle").stringValue; t.stringValue = s.FindPropertyRelative("madeText").stringValue; s.FindPropertyRelative("picture").objectReferenceValue = null; GUI.FocusControl(null); }
        }
        if (serializedObject.ApplyModifiedProperties()) b.Show();
    }
}
