using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TargetingReticleManager : MonoBehaviour
{
    [SerializeField] private GameObject reticlePrefab;
    private TargetingState targetingState;

    private GameObject playerCamera;
    private readonly Dictionary<GameObject, GameObject> activeReticles = new Dictionary<GameObject, GameObject>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        AddTargetReticle(CombatManager.ClosestEnemy);

        targetingState = TargetingState.ClosestTarget;
        playerCamera = Camera.main.gameObject;
    }

    private void OnEnable()
    {
        CombatManager.OnClosestEnemyChanged += ClosestTargetReticle;
    }

    private void OnDisable()
    {
        CombatManager.OnClosestEnemyChanged -= ClosestTargetReticle;
    }

    private void LateUpdate()
    {
        foreach (var (reticle, target) in activeReticles.ToList())
        {
            Vector3 lookVector = playerCamera.transform.position - reticle.transform.position;
            Quaternion lookRotation = Quaternion.LookRotation(-lookVector, playerCamera.transform.up);

            reticle.transform.rotation = lookRotation;
        }
    }

    private void UpdateTargetingState(TargetingState targetingState)
    {
        this.targetingState = targetingState;

        if (targetingState == TargetingState.ClosestTarget)
            AddTargetReticle(CombatManager.ClosestEnemy);
        else
            Debug.Log("");
    }

    /// <summary>
    /// Clears all existing reticles, and sets a reticle on the closest target.
    /// </summary>
    private void ClosestTargetReticle(GameObject target)
    {
        ClearReticles();
        AddTargetReticle(target);
    }

    /// <summary>
    /// Clears all existing reticles, and sets a reticle on each target.
    /// </summary>
    private void AllTargetReticle()
    {
        ClearReticles();

        foreach (GameObject target in CombatManager.Instance.GetEnemiesInCombat())
            AddTargetReticle(target);
    }

    /// <summary>
    /// Adds a reticle on a specific target.
    /// </summary>
    private void AddTargetReticle(GameObject target)
    {
        if (target == null)
            return;

        GameObject newReticle = CombatObjectPool.Instance.GetPooledObject(reticlePrefab);
        activeReticles.Add(newReticle, target);

        newReticle.SetActive(true);
        newReticle.transform.position = target.transform.position;
    }

    /// <summary>
    /// Clears all active reticles.
    /// </summary>
    private void ClearReticles()
    {
        // Clear active reticles
        foreach (var (reticle, target) in activeReticles.ToList())
            reticle.gameObject.SetActive(false);

        activeReticles.Clear();
    }
}

public enum TargetingState
{
    ClosestTarget,
    AllTarget
}