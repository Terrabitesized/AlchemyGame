using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractionManager : MonoBehaviour
{
    public static event Action<IInteractable> OnInteractableChanged;
    public static event Action<IInteractable> OnInteractableCleared;

    private static IInteractable currentInteractable;

    [SerializeField] private InputHandler inputHandler;

    private void Start()
    {
        inputHandler.PlayerInput.Overworld.Interact.performed += Interact;
    }

    private void OnDisable()
    {
        inputHandler.PlayerInput.Overworld.Interact.performed -= Interact;
    }

    private void Interact(InputAction.CallbackContext context)
    {
        if (currentInteractable != null)
            currentInteractable.Interact();
    }

    private void OnTriggerEnter(Collider other)
    {
        IInteractable interactable = other.GetComponent<IInteractable>();
        if (interactable != null)
            SetInteractable(interactable);
    }

    private void OnTriggerExit(Collider other)
    {
        IInteractable interactable = other.GetComponent<IInteractable>();

        if (interactable != null && interactable == currentInteractable)
            ClearInteractable(interactable);
    }

    private void SetInteractable(IInteractable interactable)
    {
        currentInteractable = interactable;
        OnInteractableChanged?.Invoke(interactable);

        interactable.InteractRangeEnter();
    }

    private static void ClearInteractable(IInteractable interactable)
    {
        currentInteractable = null;
        OnInteractableCleared?.Invoke(interactable);

        interactable.InteractRangeExit();
    }
}
