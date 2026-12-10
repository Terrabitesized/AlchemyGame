using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class RoamingEnemy : MonoBehaviour
{
    [Header("Important Vars")]
    public List<GameObject> Enemies;
    public Tutorial tutorialType;
    [SerializeField] private Transform playerPos;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private LayerMask whatIsGround, whatIsPlayer;
    [SerializeField] private float waitTime = 2f; // Seconds to wait at each patrol point
    [SerializeField] private float maxChaseDistance = 15f; // Max distance from home before giving up
    private bool waiting = false;
    private float waitTimer = 0f;
    private bool returningHome = false;
    private bool canMove = true;

    [Header("Patrolling")]
    public Vector3 walkPoint;
    private bool walkPointSet;
    [SerializeField] private float walkPointRange;
    [SerializeField] private Vector3 homePoint;

    [Header("States")]
    [SerializeField] private float sightRange;
    private bool playerInSightRange;

    // AI STUFF

    private void OnEnable()
    {
        agent.enabled = InputHandler.Context == InputContext.Overworld;

        InputHandler.OnInputContextChanged += HandleInputChange;
    }

    private void OnDisable()
    {
        InputHandler.OnInputContextChanged -= HandleInputChange;
    }

    private void Awake()
    {
        playerPos = GameObject.FindWithTag("Player").transform;
        agent = GetComponent<NavMeshAgent>();
    }

    public void SetHomePoint(Vector3 newHomePoint)
    {
        homePoint = newHomePoint;

        // Make sure the enemy starts its patrol from its new location
        walkPointSet = false;
        returningHome = false;
        waiting = false;

        // Make sure the agent knows where it is
        if (agent != null && agent.isOnNavMesh)
        {
            agent.Warp(newHomePoint);
        }
    }

    void Update()
    {
        if (!enabled || !canMove) return;

        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, whatIsPlayer);

        if (returningHome)
        {
            ReturnHome();
            return; 
        }

        if (playerInSightRange)
            Chasing();
        else
            Patroling();
    }

    private void Patroling()
    {
        if (!agent.enabled)
            return;

        if (waiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waiting = false;
                walkPointSet = false;
            }
            return;
        }

        if (!walkPointSet)
        {
            SearchWalkPoint();
        }
        else
        {
            agent.SetDestination(walkPoint);

            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                StartWaiting();
            }
        }
    }

    private void StartWaiting()
    {
        if (!agent.enabled)
            return;

        waiting = true;
        waitTimer = waitTime;
        agent.ResetPath(); // Stop moving during wait
    }

    private void SearchWalkPoint()
    {
        if (!agent.enabled)
            return;


        // Pick a random direction around the home point
        Vector3 randomDirection = Random.insideUnitSphere * walkPointRange;
        randomDirection += homePoint; // Use homePoint to keep enemy in area

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, walkPointRange, NavMesh.AllAreas))
        {
            walkPoint = hit.position;
            walkPointSet = true;
        }
    }

    private void Chasing()
    {
        if (!agent.enabled)
            return;

        // If too far from home, start returning and stop chasing
        float distFromHome = Vector3.Distance(transform.position, homePoint);
        if (distFromHome > maxChaseDistance)
        {
            returningHome = true;
            agent.SetDestination(homePoint);
            return;
        }

        agent.SetDestination(playerPos.position);
    }

    private void ReturnHome()
    {
        if (!agent.enabled)
            return;

        agent.SetDestination(homePoint);

        if (!agent.pathPending && agent.remainingDistance < maxChaseDistance - 5)
        {
            returningHome = false;
            walkPointSet = false; // Go back to patrolling
        }
    }


    // NON AI STUFF

    private void OnTriggerEnter(Collider other)
    {
        if(other.tag == "Player")
        {
            CombatSetup(other);
        }
    }

    private void CombatSetup(Collider player)
    {
        StaticCombatData.SetupCombat(player.gameObject.transform, Enemies, CombatType.Normal);

        if (ScreenShatter.Instance != null)
            StartCoroutine(ScreenShatter.Instance.TakeScreenshot());

        if(OverworldManager.Instance != null)
            SceneManager.LoadScene(OverworldManager.Instance.CurrentZoneCombatSceneName);
        else
            SceneManager.LoadScene("CombatTestScene");
    }

    public void HandleInputChange(InputContext context)
    {
        SetCanMove(context == InputContext.Overworld);
    }

    public void SetCanMove(bool val) { agent.enabled = val; }
}
