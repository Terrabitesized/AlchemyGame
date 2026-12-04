using System.Collections.Generic;
using UnityEngine;

public class TargetingReticleManager : MonoBehaviour
{
    [SerializeField] private GameObject reticlePrefab;

    private GameObject playerCamera;
    private readonly List<GameObject> activeReticles = new List<GameObject>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerCamera = Camera.main.gameObject;
        SetDefaultReticle(CombatManager.ClosestEnemy);
    }

    private void OnEnable()
    {
        CombatManager.OnClosestEnemyChanged += SetDefaultReticle;
    }

    private void OnDisable()
    {
        CombatManager.OnClosestEnemyChanged -= SetDefaultReticle;
    }

    private void LateUpdate()
    {
        foreach(GameObject reticle in activeReticles)
        {
            Vector3 lookVector = playerCamera.transform.position - reticle.transform.position;
            Quaternion lookRotation = Quaternion.LookRotation(-lookVector, playerCamera.transform.up);

            reticle.transform.rotation = lookRotation;
        }
    }

    private void SetDefaultReticle(GameObject closestEnemy)
    {
        if (closestEnemy == null)
            return;

        // Clear active reticles
        for (int i = activeReticles.Count - 1; i >= 0; i--)
        {
            activeReticles[i].gameObject.SetActive(false);
            activeReticles.Remove(activeReticles[i]);
        }

        activeReticles.Add(CombatObjectPool.Instance.GetPooledObject(reticlePrefab));
        activeReticles[0].SetActive(true);
        activeReticles[0].transform.position = closestEnemy.transform.position;
    }
}
