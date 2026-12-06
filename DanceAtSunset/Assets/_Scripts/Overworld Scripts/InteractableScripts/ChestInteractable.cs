using System;
using System.Collections;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SaveableObject))]
public class ChestInteractable : MonoBehaviour, IInteractable
{
    public static event Action<ChestReward> OnChestOpened;
    public string InteractionPrompt => !hasBeenOpened ?
        "Press F to Open!" : "";

    [Header("Reward Parameters")]
    [SerializeField] private ChestReward reward;

    [FoldoutGroup("Animation Parameters")]
    [SerializeField] private GameObject openingVFX;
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

        PlayerSession.PlayerData.ModifyGold(reward.GoldReward);
        PlayerSession.PlayerData.AddExperience(reward.ExperienceReward);
        OnChestOpened?.Invoke(reward);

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

        // Spawn opening VFX
        GameObject newVFX = Instantiate(openingVFX);
        newVFX.transform.localPosition = transform.localPosition;
        newVFX.transform.localRotation = transform.localRotation;

        // Animate opening
        float progress = 0f;
        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / chestRotationTime;

            chestLid.transform.localRotation = Quaternion.Slerp(startRotation, endRotation, chestRotationCurve.Evaluate(progress));
        }

        yield return new WaitForSeconds(2f);
        Destroy(newVFX);
    }
}

[Serializable]
public class ChestReward
{
    public int GoldReward;
    public int ExperienceReward;
}