using UnityEngine;
using UnityEngine.InputSystem;

public class ChestInteractable : MonoBehaviour, IInteractable
{
    public string InteractionPrompt => "This is an interface that can just be used on anything interactable";
    private bool hasBeenOpened = false;
    private SaveableObject saveableObjectData;

    private void Start()
    {
        saveableObjectData = GetComponent<SaveableObject>();

        // Retrieve saved state
        hasBeenOpened = WorldStateManager.Instance.GetFlag(
            saveableObjectData.UniqueID, "Opened");

        if(hasBeenOpened)
            ApplyOpenedState();
    }

    public void Interact()
    {
        if(hasBeenOpened) return;

        // Implement the logic to open the chest here
        Debug.Log("Chest opened!");
        PlayerSession.PlayerData.ModifyGold(20);
        hasBeenOpened = true;

        WorldStateManager.Instance.SetFlag(
            saveableObjectData.UniqueID, "Opened", true);

        ApplyOpenedState();
    }

    public void InteractRangeEnter()
    {

    }

    public void InteractRangeExit()
    {

    }

    private void ApplyOpenedState()
    {
        transform.localScale = Vector3.one;
    }
}