using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SaveableObject))]
public class SaveableObjectEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SaveableObject saveable = (SaveableObject)target;

        EditorGUILayout.Space(10);

        if (!saveable.HasID)
        {
            EditorGUILayout.HelpBox(
                "This object does not have a Save ID.",
                MessageType.Warning
            );

            if (GUILayout.Button("Generate Save ID"))
            {
                Undo.RecordObject(saveable, "Generate Save ID");

                saveable.GenerateID();

                EditorUtility.SetDirty(saveable);

                if (PrefabUtility.IsPartOfPrefabInstance(saveable))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(saveable);
            }
        }
        else
        {
            EditorGUILayout.LabelField("Save ID", saveable.UniqueID);

            EditorGUILayout.HelpBox(
                "This object's Save ID is assigned.",
                MessageType.Info
            );
        }
    }
}