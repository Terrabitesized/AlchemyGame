using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class SaveableObjectValidator
{
    [MenuItem("Tools/Save System/Validate Save IDs")]
    public static void ValidateSaveIDs()
    {
        SaveableObject[] saveables = Object.FindObjectsByType<SaveableObject>(FindObjectsInactive.Include);

        Dictionary<string, List<SaveableObject>> idGroups = new();

        int missingIDs = 0;

        foreach (SaveableObject saveable in saveables)
        {
            // Only validate objects belonging to loaded scenes.
            if (!saveable.gameObject.scene.IsValid() ||
                !saveable.gameObject.scene.isLoaded)
                continue;

            if (!saveable.HasID)
            {
                Debug.LogWarning(
                    $"SaveableObject is missing an ID: {saveable.name}",
                    saveable
                );

                missingIDs++;
                continue;
            }

            if (!idGroups.ContainsKey(saveable.UniqueID))
                idGroups.Add(saveable.UniqueID, new List<SaveableObject>());

            idGroups[saveable.UniqueID].Add(saveable);
        }

        int duplicateCount = 0;

        foreach (var group in idGroups)
        {
            if (group.Value.Count <= 1)
                continue;

            duplicateCount++;

            Debug.LogError(
                $"Duplicate Save ID found: {group.Key}",
                group.Value[0]
            );

            foreach (SaveableObject saveable in group.Value)
            {
                Debug.LogError(
                    $"Object sharing duplicate ID: {saveable.name} " +
                    $"(Scene: {saveable.gameObject.scene.name})",
                    saveable
                );
            }
        }

        Debug.Log(
            $"Save ID Validation Complete!\n" +
            $"Objects Checked: {saveables.Length}\n" +
            $"Missing IDs: {missingIDs}\n" +
            $"Duplicate ID Groups: {duplicateCount}"
        );
    }
}