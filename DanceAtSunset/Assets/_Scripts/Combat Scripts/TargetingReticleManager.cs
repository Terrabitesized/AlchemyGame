using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal.Internal;

public class TargetingReticleManager : MonoBehaviour
{
    [Header("Inspector References")]
    [SerializeField] private GameObject reticlePrefab;
    [SerializeField] private Material reticleMaterial;

    [Header("Animation Parameters")]
    [SerializeField] private float maxReticleScale;
    [SerializeField] private float minReticleScale;
    [SerializeField] private float reticleScaleSpeed;
    [SerializeField] private float reticleRotationSpeed;
    [SerializeField] private Color enemyTargetColor;
    [SerializeField] private Color playerTargetColor;
    private TargetingState targetingState;

    private readonly int RETICLE_SCALE = Shader.PropertyToID("_Scale");
    private readonly int RETICLE_COLOR = Shader.PropertyToID("_MainColor");

    private GameObject playerCamera;
    private readonly Dictionary<GameObject, GameObject> activeReticles = new Dictionary<GameObject, GameObject>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartCoroutine(LateStart());
    }

    private IEnumerator LateStart()
    {
        yield return new WaitForEndOfFrame();
        AddTargetReticle(CombatManager.ClosestEnemy);

        targetingState = TargetingState.ClosestTarget;
        playerCamera = Camera.main.gameObject;
    }

    private void OnEnable()
    {
        CombatManager.OnClosestEnemyChanged += ClosestTargetReticle;
        CombatManager.OnSpellPrimed += OnSpellPrimed;
        CombatManager.OnSpellCompleted += ResetReticleState;
        CombatManager.OnSpellFail += ResetReticleState;
    }

    private void OnDisable()
    {
        CombatManager.OnClosestEnemyChanged -= ClosestTargetReticle;
        CombatManager.OnSpellPrimed -= OnSpellPrimed;
    }

    private void LateUpdate()
    {
        if (playerCamera == null)
            return;

        foreach (var (reticle, target) in activeReticles.ToList())
        {
            if (reticle == null || target == null)
            {
                ResetReticleState();
                break;
            }

            reticle.transform.position = target.GetComponentInChildren<Renderer>().bounds.center;

            Vector3 lookVector = playerCamera.transform.position - reticle.transform.position;
            Quaternion lookRotation = Quaternion.LookRotation(-lookVector, playerCamera.transform.up);

            reticle.transform.rotation = lookRotation;
        }

        float reticleScaleOffset = (maxReticleScale - minReticleScale) / 2;

        reticleMaterial.SetFloat(RETICLE_SCALE, reticleScaleOffset *
            Mathf.Sin(Time.time * reticleScaleSpeed) + minReticleScale);
    }

    private void OnSpellPrimed(Spell spell)
    {
        TargetingStrategy strategy = spell.spellAbility.targetingStrategy;

        switch (strategy)
        {
            case SingleTargeting:
                ClosestTargetReticle(CombatManager.ClosestEnemy);
                Debug.Log("I USED A SINGLE TARGET SPELL");
                break;

            case SelfTargeting:
                SelfTargetReticle();
                Debug.Log("I USED A SINGLE TARGET SPELL");
                break;

            case AllTargeting:
                AllTargetReticle();
                Debug.Log("I USED A ALL TARGET SPELL");
                break;

            default:
                break;
        }
    }

    private void ResetReticleState()
    {
        ClosestTargetReticle(CombatManager.ClosestEnemy);
    }

    /// <summary>
    /// Clears all existing reticles, and sets a reticle on the closest target.
    /// </summary>
    private void ClosestTargetReticle(GameObject enemy)
    {
        ClearReticles();
        AddTargetReticle(enemy);
        reticleMaterial.SetColor(RETICLE_COLOR, enemyTargetColor);
    }

    /// <summary>
    /// Sets a reticle on the player
    /// </summary>
    private void SelfTargetReticle()
    {
        ClearReticles();
        AddTargetReticle(CombatManager.Instance.GetPlayerGameObject());
        reticleMaterial.SetColor(RETICLE_COLOR, playerTargetColor);
    }

    /// <summary>
    /// Clears all existing reticles, and sets a reticle on each target.
    /// </summary>
    private void AllTargetReticle()
    {
        ClearReticles();

        foreach (GameObject target in CombatManager.Instance.GetEnemiesInCombat())
            AddTargetReticle(target);

        reticleMaterial.SetColor(RETICLE_COLOR, enemyTargetColor);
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
        newReticle.transform.position = target.GetComponentInChildren<Renderer>().bounds.center;
    }

    /// <summary>
    /// Clears all active reticles.
    /// </summary>
    private void ClearReticles()
    {
        // Clear active reticles
        foreach (var (reticle, target) in activeReticles.ToList())
        {
            reticle.gameObject.SetActive(false);
            reticle.transform.SetParent(CombatObjectPool.Instance.gameObject.transform, false);
        }

        activeReticles.Clear();
    }
}

public enum TargetingState
{
    ClosestTarget,
    AllTarget
}