using System;
using System.Collections;
using System.Collections.Generic;
using Alchemy.Inspector;
using TMPro;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;
using Action = System.Action;

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance;
    public List<GameObject> DEFAULT_ENEMIES = new List<GameObject>();
    private readonly Vector3 PLAYER_START_POS = new Vector3(0f, 0f, -10);

    [Header("DYNAMIC COMBAT PARAMETERS")]
    public bool CombatFlow = true; // When false, likely affects all params below
    public bool ItemsCanSpawn = true;
    public bool EnemiesCanAttack = true;
    public bool ProcessEnemyDeaths = true;

    [Header("IMPORTANT COMBAT VARIABLES")]
    public readonly int MaxEnemyCount = 3;
    public float ArenaSize = 18f;
    public bool IsBattleOver = false;
    public bool CanCollectCrystals = true;

    public static event Action<GameObject> OnClosestEnemyChanged;
    public static GameObject ClosestEnemy { get; private set; }

    public InputHandler InputHandler;

    [Header("Manager References")]
    [SerializeField] private PotionManager pm;
    [SerializeField] private GameObject victoryCam;
    [SerializeField] private GameObject combatBarrier;
    [SerializeField] private TargetingManager targetingManager;
    private bool finalSequencePlaying = false;

    [FoldoutGroup("Battle Start Animation")]
    [SerializeField] private CanvasGroup normalBattleCanvasGroup;
    [FoldoutGroup("Battle Start Animation")]
    [SerializeField] private CanvasGroup bossBattleCanvasGroup;
    [FoldoutGroup("Battle Start Animation")]
    [SerializeField] private AnimationCurve battleStartAlphaCurve;
    [FoldoutGroup("Battle Start Animation")]
    [SerializeField] private AnimationCurve battleStartPositionCurve;
    [FoldoutGroup("Battle Start Animation")]
    [SerializeField] private float battleStartAnimationDuration;

    [SerializeField] private GameObject map;

    [Header("Inherited Variables")]
    public bool AutoFireCrystals = false;
    public int MaxCrystalCount = 3;
    [SerializeField] private List<int> inheritedSpellID = new List<int>();
    private List<Spell> equippedSpells = new List<Spell>();

    [SerializeField] private List<bool> spellCooldowns = new List<bool>();
    private VisualEffect castingVFX;
    private int currentSpell = -1;
    private int healthThreshold = -1;
    private Coroutine castCoroutine;
    [SerializeField] private Ultimate ultimate;
    private GameObject cutsceneResources;

    [SerializeField] private TextMeshProUGUI subtitles;
    private AbilityPopupAnimator playerSpellPopup;

    [SerializeField] private GameObject player;
    private Stats playerStats;

    [Header("Dynamic Combat Variables")]
    [SerializeField] private List<CombatCrystal> collectedCrystals = new List<CombatCrystal>();
    [SerializeField] private List<GameObject> enemiesInCombat = new List<GameObject>();
    private List<GameObject> inheritedEnemies;
    private int numberOfCrystals = 0;

    public static int resonanceCharge = -1;
    public static int resonanceChargeMax = 15;

    [Header("Victory Variables")]
    [SerializeField] private int experienceEarned = 0;
    [SerializeField] private int damageDealt = 0;
    [SerializeField] private int damageTaken = 0;
    [SerializeField] private int ingredientsCollected = 0;
    [SerializeField] private int timeTaken = 0;
    private bool wantsToCast;

    // EVENTS
    public static event Action<int> OnCombatStart; // # of enemies present
    public static event Action<bool> OnCombatEnd; // true if win, false if lose

    public static event Action<GameObject> OnEnemyAdded;
    public static event Action<IDamagable> OnEnemyRemoved;

    public static event Action<Spell> OnSpellPrimed; // Invoked right when key is pressed
    public static event Action OnSpellCast; // Invoked when spell is meant to take effect
    public static event Action OnSpellCompleted; // Invoked once a spell finished casting and dealt its effect
    public static event Action OnSpellFail; // When a spell is cancelled or interupted

    public static event Action OnUltimateQueued;

    public static event Action OnCrystalsFired;
    public static event Action OnCrystalsCleared;
    public static event Action OnCrystalsManuallyCleared; // Fires when the player manually clears their ingredients

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(this.gameObject);

        ClosestEnemy = null;

        // Set combat flow
        CombatFlow = true;

        // Reset Ultimate charge
        resonanceCharge = StaticCombatData.resonanceCharge;

        // Set spells
        if(PlayerSession.PlayerData.EquippedSpellIDs != null)
        {
            foreach(int ID in PlayerSession.PlayerData.EquippedSpellIDs)
                equippedSpells.Add(GameDatabase.Instance.GetSpell(ID));
        }

        // Spawn the player's prefav, will need loaded stats at a later point
        GameObject playPrefab = Instantiate(player);
        player = playPrefab;
        SetPlayerPosition(PLAYER_START_POS);

        targetingManager = player.GetComponentInChildren<TargetingManager>();
        castingVFX = player.GetComponentInChildren<VisualEffect>();
        castingVFX.gameObject.SetActive(false);
        playerSpellPopup = player.GetComponentInChildren<AbilityPopupAnimator>();
        playerSpellPopup.gameObject.SetActive(false);

        // Set spells to true
        for (int i = 0; i < equippedSpells.Count; i++)
            spellCooldowns.Add(true);

        // Enable combat input
        InputHandler?.EnableCombatInput();

        // Check for tutorial status
        if (StaticCombatData.TutorialType != Tutorial.None)
            TutorialManager.SetupTutorial(InputHandler);

        // Load data from StaticCombatData
        if(StaticCombatData.enemies != null && StaticCombatData.enemies.Count > 0)
            inheritedEnemies = new List<GameObject>(StaticCombatData.enemies);
        else
            inheritedEnemies = new List<GameObject>(DEFAULT_ENEMIES);

        // Set arena size based on CombatType
        switch (StaticCombatData.CombatType)
        {
            case CombatType.Normal:
                ArenaSize = 18f;
                break;
            case CombatType.Boss:
                ArenaSize = 25f;
                break;
        }

        // Pre-load any ultimate related effects
        if (ultimate.HideMap)
        {
            GameObject ultMap = Instantiate(ultimate.CutsceneMap);
            ultMap.transform.position = Vector3.zero;
            ultMap.SetActive(false);
        }


        // TODO CYRENE: This is a FUCKASS way of doing this plz fix when you can be
        // bothered to find a better solution
        cutsceneResources = Instantiate(ultimate.CutsceneResources);
        cutsceneResources.transform.position = Vector3.zero;
        cutsceneResources.SetActive(false);

        ultimate.SetCutsceneAnimator(cutsceneResources.GetComponentInChildren<Animator>());

        // Set size of combat barrier
        float size = ArenaSize / 18f;
        combatBarrier.transform.localScale = Vector3.one * size;

        // Lock player mouse
        Cursor.lockState = CursorLockMode.Locked;

        UpdateClosestEnemy();
    }

    private void OnEnable()
    {
        DamageCrystal.OnCrystalCollected += AddCrystal;

        CombatPlayerStats.OnPlayerDamaged += DamageTakenDuringCast;
        CombatPlayerStats.OnPlayerDied += OnPlayerDied;

        InputHandler.PlayerInput.Combat.Ultimate.performed += CastUltimateAbility;
        InputHandler.PlayerInput.Combat.ClearIngredients.performed += ClearCrystals;

        InputHandler.PlayerInput.Combat.Spell1.started += CastSpell;
        InputHandler.PlayerInput.Combat.Spell2.started += CastSpell;
        InputHandler.PlayerInput.Combat.Spell3.started += CastSpell;
        InputHandler.PlayerInput.Combat.CancelSpell.started += StopSpell;

        InputHandler.PlayerInput.Combat.FireCrystals.started += ManuallyFireCrystals;
    }

    private void OnDisable()
    {
        DamageCrystal.OnCrystalCollected -= AddCrystal;

        CombatPlayerStats.OnPlayerDamaged -= DamageTakenDuringCast;
        CombatPlayerStats.OnPlayerDied -= OnPlayerDied;

        InputHandler.PlayerInput.Combat.Ultimate.performed -= CastUltimateAbility;
        InputHandler.PlayerInput.Combat.ClearIngredients.performed -= ClearCrystals;

        InputHandler.PlayerInput.Combat.Spell1.started -= CastSpell;
        InputHandler.PlayerInput.Combat.Spell2.started -= CastSpell;
        InputHandler.PlayerInput.Combat.Spell3.started -= CastSpell;
        InputHandler.PlayerInput.Combat.CancelSpell.started -= StopSpell;

        InputHandler.PlayerInput.Combat.FireCrystals.started -= ManuallyFireCrystals;
    }

    private void OnDestroy()
    {
        Instance = null;
    }

    void Start()
    {
        StartCoroutine(BattleStartAnimation());

        player.transform.position = new Vector3(0f, 1f, -15f);

        // Set reference to PlayerStats
        playerStats = player.GetComponent<CombatPlayerStats>().Stats;

        // Start counting battle duration
        StartCoroutine(increaseTimeTaken());

        subtitles = CombatCanvas.Instance?.GetSubtitles();

        // Check to make sure enemy data was properly loaded
        if (inheritedEnemies.Count == 0)
            IsBattleOver = true;
        else
        {
            // Spawn enemies based on what enemies were in spawned roamable in overworld
            if (inheritedEnemies.Count > 0)
            {
                // Spawn the only enemy in center
                if (inheritedEnemies.Count == 1)
                {
                    GameObject temp = Instantiate(inheritedEnemies[0]);
                    temp.GetComponent<BehaviorGraphAgent>().SetVariableValue<GameObject>("Self", temp);
                    temp.transform.position = new Vector3(0f, 0f, 0f);

                    // Reassign reference to clone, as to not modify prefab
                    SetEnemyName(temp, inheritedEnemies[0].name);
                    enemiesInCombat.Add(temp);
                    OnEnemyAdded?.Invoke(temp);
                }
                else
                {
                    // Spawn enemies slightly spread apart
                    for (int i = 0; i < inheritedEnemies.Count; i++)
                    {
                        GameObject temp = Instantiate(inheritedEnemies[i]);
                        temp.name = inheritedEnemies[i].name;
                        temp.GetComponent<BehaviorGraphAgent>().SetVariableValue<GameObject>("Self", temp);
                        float x_Pos = UnityEngine.Random.Range(-5f, 5f);
                        float z_Pos = UnityEngine.Random.Range(-5f, 5f);
                        temp.transform.position = new Vector3(x_Pos, 0f, z_Pos);

                        // Reassign reference to clone, as to not modify prefab
                        SetEnemyName(temp, inheritedEnemies[i].name);
                        enemiesInCombat.Add(temp);
                        OnEnemyAdded?.Invoke(temp);
                    }
                }
            }
            else
            {
                // End combat
                IsBattleOver = true;
            }

            // Set up Potion Manager
            //pm.SetupPM(player, enemiesInCombat);

            // Invoke combat start event
            OnCombatStart?.Invoke(enemiesInCombat.Count);

        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsBattleOver && CombatFlow)
        {
            if (enemiesInCombat.Count == 0)
            {
                Debug.Log("All enemies have died! Game should end");
                IsBattleOver = true;

                // Save resonanceCharge for next fight
                StaticCombatData.resonanceCharge = resonanceCharge;

                // TODO CYRENE: ADD EXP HERE UNLESS DONE DYNAMICALLY PER ENEMY KILL
                PlayerSession.PlayerData.SetHealth(playerStats.CurrentHealth);

                if (!finalSequencePlaying)
                {
                    OnCombatEnd?.Invoke(true);

                    CombatCanvas.Instance?.VictoryCanvas(player, victoryCam,
                        experienceEarned, damageDealt, damageTaken, ingredientsCollected,
                        timeTaken);

                    finalSequencePlaying = true;
                }
            }

            UpdateClosestEnemy();
        }
    }

    private void UpdateClosestEnemy()
    {
        // Determine closest enemy
        if (enemiesInCombat.Count == 1)
            ClosestEnemy = enemiesInCombat[0];

        GameObject tempClosestEnemy = null;
        float closestDistance = float.MaxValue;

        foreach (GameObject enemy in enemiesInCombat)
        {
            if (enemy == null)
                continue;

            float distance = (enemy.transform.position - player.transform.position).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                tempClosestEnemy = enemy;
            }
        }

        if (ClosestEnemy != tempClosestEnemy)
            OnClosestEnemyChanged?.Invoke(tempClosestEnemy);

        ClosestEnemy = tempClosestEnemy;
    }

    private IEnumerator BattleStartAnimation()
    {
        CanvasGroup target = StaticCombatData.CombatType == CombatType.Boss ?
            bossBattleCanvasGroup : normalBattleCanvasGroup;

        float progress = 0f;
        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / battleStartAnimationDuration;


            target.gameObject.transform.localPosition = 
                new Vector3(battleStartPositionCurve.Evaluate(progress), .01f, 0f);
            target.alpha = battleStartAlphaCurve.Evaluate(progress);
        }
    }

    #region SPELL_CASTING
    public void CastSpell(InputAction.CallbackContext context)
    {
        int index = -1;

        switch (context.action.name)
        {
            case "Spell1":
                index = 0;
                break;

            case "Spell2":
                index = 1;
                break;

            case "Spell3":
                index = 2;
                break;
        }

        if (index > -1 && index < equippedSpells.Count && spellCooldowns[index] && castCoroutine == null)
        {
            castCoroutine = StartCoroutine(PlayerBeginCast(equippedSpells[index], index));
            spellCooldowns[index] = false;
        }
    }
    
    public IEnumerator PlayerBeginCast(Spell spell, int spellIndex)
    {
        yield return new WaitForEndOfFrame();
        CanCollectCrystals = false;

        var ability = spell.spellAbility;

        playerSpellPopup
                ?.GetComponent<AbilityPopupAnimator>()
                ?.StopPopupImmediate();

        OnSpellPrimed?.Invoke(spell);
        currentSpell = spellIndex;

        if (ability.requiresCasting)
        {
            playerSpellPopup.gameObject.SetActive(true);
            playerSpellPopup.Init(
                ability.castDuration,
                spell.spellName
            );

            castingVFX.gameObject.SetActive(true);
            castingVFX.SetFloat("Duration", ability.castDuration);

            healthThreshold = (int)(playerStats.CurrentHealth - 
                (playerStats.MaxHealth * spell.SpellHealthThreshold));

            // Wait until the cast duartion is up
            yield return GameFlowUtility.WaitForGameplaySeconds(ability.castDuration);

            OnSpellCast?.Invoke();

            // Execute the Ability
            ability.Target(targetingManager, player.GetComponent<IDamagable>());
            currentSpell = -1;

            // Wait a small amount longer to allow for visual effects to despawn
            yield return GameFlowUtility.WaitForGameplaySeconds(.5f);

            StartCoroutine(SpellCooldown(spell.SpellCooldown, spellIndex));
            CombatCanvas.Instance?.SetSpellCooldown(spell, spellIndex);
            castCoroutine = null;
            CanCollectCrystals = true;
            castingVFX.gameObject.SetActive(false);

            OnSpellCompleted?.Invoke();
        }
    }

    private IEnumerator SpellCooldown(float cooldown, int spellIndex)
    {
        yield return GameFlowUtility.WaitForGameplaySeconds(cooldown);
        spellCooldowns[spellIndex] = true;
    }

    private void DamageTakenDuringCast(int damage, IDamagable player)
    {
        if (currentSpell == -1)
            return;

        if(playerStats.CurrentHealth < healthThreshold || playerStats.CurrentHealth <= 0)
        {
            StopSpell();
            healthThreshold = -1;
        }
    }

    public void StopSpell(InputAction.CallbackContext c)
    {
        if(currentSpell == -1) return;

        StopSpell();
    }

    public void StopSpell()
    {
        if(castCoroutine != null || currentSpell == -1)
        {
            StopCoroutine(castCoroutine);
            castCoroutine = null;
            castingVFX.gameObject.SetActive(false);
            playerSpellPopup.StopPopupImmediate();
            spellCooldowns[currentSpell] = true;

            CanCollectCrystals = true;

            OnSpellFail?.Invoke();
        }
    }
    #endregion

    public void OnPlayerDied()
    {
        IsBattleOver = true;

        if (!finalSequencePlaying)
        {
            OnCombatEnd?.Invoke(false);

            CombatCanvas.Instance?.DefeatCanvas(player);

            finalSequencePlaying = true;
        }
    }

    public void AddCrystal(CombatCrystal crystal)
    {
        if (!CanCollectCrystals)
            return;

        collectedCrystals.Add(crystal);

        // Up victory tally
        ingredientsCollected++;

        // Increase Resonance Charge
        if (resonanceCharge < resonanceChargeMax)
            resonanceCharge++;

        string hexColor = "#" + ColorUtility.ToHtmlStringRGB(crystal.color);

        if (numberOfCrystals == 0)
            subtitles.SetText($"<color={hexColor}>" + crystal.crystalSpell.spellName + "</color>");
        else if (numberOfCrystals > 0)
            subtitles.SetText(subtitles.text + " + " + $"<color={hexColor}>" + crystal.crystalSpell.spellName + "</color>");
        else if(numberOfCrystals == MaxCrystalCount && !AutoFireCrystals)
            subtitles.SetText("PRESS F TO FIRE!");

        numberOfCrystals++;

        if (!AutoFireCrystals)
            return;

        if (numberOfCrystals == MaxCrystalCount)
        {
            wantsToCast = true;
            StartCoroutine(FireAllCrystals());
        }

    }

    private void ManuallyFireCrystals(InputAction.CallbackContext context)
    {
        if (AutoFireCrystals)
            return;

        if (numberOfCrystals == MaxCrystalCount)
        {
            wantsToCast = true;
            StartCoroutine(FireAllCrystals());
        }
    }

    private IEnumerator FireAllCrystals()
    {
        subtitles.SetText("Empty");

        yield return new WaitForEndOfFrame();
        // CAST ALL SPELLS
        OnCrystalsFired?.Invoke();

        ClearCrystals();
        OnCrystalsCleared?.Invoke();
    }

    private void ClearCrystals()
    {
        collectedCrystals.Clear();

        numberOfCrystals = 0;
    }

    private void ClearCrystals(InputAction.CallbackContext context)
    {
        OnCrystalsManuallyCleared?.Invoke();
        ClearCrystals();
    }

    #region ULTIMATE_CASTING
    private void CastUltimateAbility(InputAction.CallbackContext context)
    {
        if (resonanceCharge >= resonanceChargeMax)
        {
            resonanceCharge = 0;
            StartCoroutine(CastUltimateCoroutine());
        }
    }

    private IEnumerator CastUltimateCoroutine()
    {
        Debug.Log("CAST ULTIMATE");
        OnUltimateQueued?.Invoke();

        CombatFlow = false;

        yield return new WaitForSeconds(1f);

        CombatFlow = true;

        yield return StartCoroutine(UltimateManager.Instance.PlayUltimate(ultimate, this));
    }
    #endregion

    #region ENEMY_ADD_REMOVE_NAME
    private void SetEnemyName(GameObject newEnemy, string originalName)
    {
        EnemyStats newStats = newEnemy.GetComponent<EnemyStats>();
        if (newStats == null)
            return;

        // Find other spawned enemies of the same type.
        List<GameObject> sameTypeEnemies = new List<GameObject>();

        foreach (GameObject enemy in enemiesInCombat)
        {
            if (enemy == null || enemy == newEnemy)
                continue;

            EnemyStats existingStats = enemy.GetComponent<EnemyStats>();

            if (existingStats != null &&
                existingStats.EnemyType == newStats.EnemyType)
            {
                sameTypeEnemies.Add(enemy);
            }
        }

        // The first enemy of this type keeps the original name.
        if (sameTypeEnemies.Count == 0)
        {
            newEnemy.name = originalName;
            return;
        }

        // Rename the first unsuffixed enemy to A.
        bool hasSuffix = false;

        foreach (GameObject enemy in sameTypeEnemies)
        {
            if (enemy.name == originalName)
            {
                enemy.name = $"{originalName} A";
                hasSuffix = true;
                break;
            }
        }

        // Find the next available suffix.
        int nextLetter = 0;

        foreach (GameObject enemy in sameTypeEnemies)
        {
            string enemyName = enemy.name;

            if (!enemyName.StartsWith(originalName + " "))
                continue;

            string suffix = enemyName.Substring(originalName.Length + 1);

            if (suffix.Length == 1 &&
                suffix[0] >= 'A' && suffix[0] <= 'Z')
            {
                nextLetter = Mathf.Max(nextLetter, suffix[0] - 'A' + 1);
            }
        }

        // If there were existing enemies but none had a suffix,
        // the new enemy should be B after the first becomes A.
        if (!hasSuffix && nextLetter == 0)
            nextLetter = 1;

        // A-Z suffixes only.
        if (nextLetter >= 26)
        {
            Debug.LogWarning($"Too many enemies named {originalName} to assign a unique A-Z suffix.");
            newEnemy.name = $"{originalName} {nextLetter + 1}";
            return;
        }

        newEnemy.name = $"{originalName} {(char)('A' + nextLetter)}";
    }

    public void AddEnemy(GameObject enemy)
    {
        Debug.Log("I have been passed " + enemy.name + " to add!");

        GameObject newEnemy = Instantiate(enemy);
        newEnemy.GetComponent<BehaviorGraphAgent>().SetVariableValue<GameObject>("Self", newEnemy);
        float x_Pos = UnityEngine.Random.Range(-10f, 10f);
        float z_Pos = UnityEngine.Random.Range(-10f, 10f);
        newEnemy.transform.position = new Vector3(x_Pos, 0f, z_Pos);

        SetEnemyName(newEnemy, enemy.name);
        enemiesInCombat.Add(newEnemy);
        OnEnemyAdded?.Invoke(newEnemy);
    }

    public void RemoveEnemy(GameObject enemy)
    {
        Debug.Log("I have been passed " + enemy.name + " to remove!");

        // Grants experience based on enemy level disparity
        //float levelMod = ((enemy.GetComponent<EnemyStats>().getLevel() - player.GetComponent<PlayerStats>().getLevel()) * .05f) + 1;
        int trueExp = Mathf.FloorToInt(enemy.GetComponent<EnemyStats>().GetExperience());
        if (trueExp > 0)
        {
            experienceEarned += trueExp;
            Debug.Log("You earned " + trueExp + " experience!");
        } else
        {
            experienceEarned += 1;
            Debug.Log("You earned " + 1 + " experience!");
        }

        // If the enemy had any popups parented to them, we need to unparent and move them
        for (int i = 0; i < transform.childCount; i++)
        {
            GameObject child = transform.GetChild(i).gameObject;

            if (child.CompareTag("CombatPopup"))
            {
                child.transform.parent = null;
                child.transform.position = new Vector3(0f, -100f, 0f);
            }
        }

        enemiesInCombat.Remove(enemy);
        OnEnemyRemoved?.Invoke(enemy.GetComponent<IDamagable>());
        Destroy(enemy);
    }
#endregion

    public static int CalculateDamage(Stats attacker, Stats defender, int basePower)
    {
        // If attackerStats == null, this is a DoT or True Damage effect
        if (attacker == null)
            return basePower;

        float attackerAttack = attacker.Attack;
        float defenderDefense = defender.Defense;

        return Mathf.RoundToInt((Mathf.Pow(attackerAttack, 1.2f) / (defenderDefense + 10f)) * basePower * 1) + 1;
    }

    public void ToggleMapVisibility(bool val)
    {
        foreach (MeshRenderer mr in map.GetComponentsInChildren<MeshRenderer>())
            mr.enabled = val;
    }

    public void ToggleArenaBarrierVisibility(bool val)
    {
        combatBarrier.SetActive(val);
    }

    public void TogglePlayerVisibility(bool val)
    {
        foreach (MeshRenderer m in player.GetComponentsInChildren<MeshRenderer>())
        {
            m.enabled = val;
        }
    }

    public void ToggleCutsceneResources(bool val)
    {
        cutsceneResources.SetActive(val);
    }

    public void SetPlayerPosition(Vector3 pos)
    {
        Debug.Log("I AM MOVING THE PLAYER!!");
        player.GetComponent<CharacterController>().enabled = false;
        player.transform.position = pos;
        player.GetComponent<CharacterController>().enabled = true;
    }

    public int GetCollectedCrystalsCount()
    {
        return collectedCrystals.Count;
    }

    public GameObject GetPlayerGameObject()
    {
        return player;
    }

    public IDamagable GetPlayerDamagable()
    {
        return player.GetComponent<IDamagable>();
    }

    public TargetingManager GetTargetingManager()
    {
        return targetingManager;
    }

    public List<GameObject> GetEnemiesInCombat()
    {
        return enemiesInCombat;
    }

    public List<IDamagable> GetDamagablesInCombat()
    {
        List<IDamagable> enemies = new List<IDamagable>();

        foreach(GameObject enemy in enemiesInCombat)
            enemies.Add(enemy.GetComponent<IDamagable>());

        return enemies;
    }

    public int GetEnemyCount()
    {
        return enemiesInCombat.Count;
    }

    public List<Spell> GetSpells()
    {
        return equippedSpells;
    }

    // VICTORY STAT SETTERS

    public void IncreaseDamageDealt(int damage)
    {
        damageDealt += damage;
    }

    public void IncreaseDamageTaken(int damage)
    {
        damageTaken += damage;
    }

    private IEnumerator increaseTimeTaken()
    {
        while(!IsBattleOver)
        {
            yield return GameFlowUtility.WaitForGameplaySeconds(1f);
            timeTaken++;
        }
    }
}

public static class GameFlowUtility
{
    public static IEnumerator WaitForGameplaySeconds(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (CombatManager.Instance != null && CombatManager.Instance.CombatFlow)
            {
                elapsed += Time.deltaTime;
            }

            yield return null;
        }
    }
}
