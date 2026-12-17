using UnityEngine;

public abstract class Item : ScriptableObject
{
    [Header("Item Info")]
    public int ItemID;
    public string ItemName;
    [TextArea] public string Description;
    public Sprite Icon;
}
