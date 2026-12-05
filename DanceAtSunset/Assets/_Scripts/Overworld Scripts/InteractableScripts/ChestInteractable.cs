using System.Collections;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SaveableObject))]
public class ChestInteractable : MonoBehaviour, IInteractable
{
    public string InteractionPrompt => !hasBeenOpened ?
        "This is an interface that can just be used on anything interactable" : "";

    [Header("Reward Parameters")]
    [SerializeField] private int goldReward;
    [SerializeField] private int experienceReward;

    [FoldoutGroup("Animation Parameters")]
    [SerializeField] private GameObject chestLid;
    [FoldoutGroup("Animation Parameters")]
    [SerializeField] private AnimationCurve chestRotationCurve;
    [FoldoutGroup("Animation Parameters")]
    [SerializeField] private float chestRotationTime = .5f;

    [ReadOnly]
    [SerializeField] private bool hasBeenOpened = false;
    private SaveableObject saveableObjectData;

    private void Start()
    {
        saveableObjectData = GetComponent<SaveableObject>();

        // Retrieve saved state
        hasBeenOpened = WorldStateManager.Instance.GetFlag(
            saveableObjectData.UniqueID, "Opened");

        if(hasBeenOpened)
            StartCoroutine(ApplyOpenedState(true));
    }

    public void Interact()
    {
        if(hasBeenOpened)
            return;

        PlayerSession.PlayerData.ModifyGold(goldReward);
        PlayerSession.PlayerData.AddExperience(experienceReward);

        hasBeenOpened = true;

        WorldStateManager.Instance.SetFlag(saveableObjectData.UniqueID, "Opened", true);

        StartCoroutine(ApplyOpenedState());
    }

    public void InteractRangeEnter()
    {

    }

    public void InteractRangeExit()
    {

    }

    private IEnumerator ApplyOpenedState(bool immediate = false)
    {
        Quaternion startRotation = chestLid.transform.localRotation;
        Quaternion endRotation = startRotation * Quaternion.Euler(135f, 0f, 0f);

        if (immediate)
        {
            chestLid.transform.localRotation = endRotation;
            yield break;
        }

        float progress = 0f;

        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / chestRotationTime;

            chestLid.transform.localRotation = Quaternion.Slerp(startRotation, endRotation, chestRotationCurve.Evaluate(progress));
        }
    }
}