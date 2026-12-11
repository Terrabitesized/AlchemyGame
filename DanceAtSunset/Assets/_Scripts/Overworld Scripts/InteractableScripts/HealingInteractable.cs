using UnityEngine;

public class HealingInteractable : MonoBehaviour, IInteractable
{
    public string InteractionPrompt => "throw new System.NotImplementedException()";

    public void Interact()
    {
        PlayerSession.PlayerData.FullHeal();
    }

    public void InteractRangeEnter()
    {

    }

    public void InteractRangeExit()
    {

    }
}
