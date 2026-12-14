using TMPro;
using UnityEngine;

public class InteractPromptUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup interactPrompt;
    [SerializeField] private TMP_Text promptText;

    private void Awake()
    {
        HidePrompt(null);
    }

    private void OnEnable()
    {
        PlayerInteractionManager.OnInteractableChanged += ShowPrompt;
        PlayerInteractionManager.OnInteractableCleared += HidePrompt;
    }

    private void OnDisable()
    {
        PlayerInteractionManager.OnInteractableChanged -= ShowPrompt;
        PlayerInteractionManager.OnInteractableCleared -= HidePrompt;
    }

    private void ShowPrompt(IInteractable interactable)
    {
        interactPrompt.alpha = 1f;

        promptText.text = interactable.InteractionPrompt;
    }

    private void HidePrompt(IInteractable interactable)
    {
        HidePrompt();
    }

    private void HidePrompt()
    {
        interactPrompt.alpha = 0f;
    }
}