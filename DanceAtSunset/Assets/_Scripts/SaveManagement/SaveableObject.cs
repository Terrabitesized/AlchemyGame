using UnityEngine;
using System;

public class SaveableObject : MonoBehaviour
{
    [SerializeField, HideInInspector]
    private string uniqueID;

    public string UniqueID => uniqueID;

    public bool HasID => !string.IsNullOrEmpty(uniqueID);

    public void GenerateID()
    {
        if (HasID)
            return;

        uniqueID = Guid.NewGuid().ToString();
    }
}