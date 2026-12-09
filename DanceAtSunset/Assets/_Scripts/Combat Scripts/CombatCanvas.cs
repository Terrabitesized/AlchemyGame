using System;
using System.Collections;
using System.Collections.Generic;
using Alchemy.Inspector;
using NUnit.Framework;
using TMPro;
using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CombatCanvas : MonoBehaviour
{
    public static CombatCanvas Instance;
    [SerializeField] private CanvasGroup combatCanvasGroup;
    private Animator combatCanvasAnimator;

    public static event Action OnStatShow;

    [Header("Health Bar UI")]
    [SerializeField] private GameObject healthBarHolder;
    [SerializeField] private TextMeshProUGUI currentHealthText;
    [SerializeField] private TextMeshProUGUI maxHealthText;
    [SerializeField] private Image healthbarImage;
    private readonly int MASK_PERCENT = Shader.PropertyToID("_MaskPercent");
    [SerializeField] private AnimationCurve damageSliderAnimCurve;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider damageSlider;
    [SerializeField] private float damageSliderAnimateTime = .5f;
    private Coroutine damageBarAnimateCoroutine;

    [SerializeField] private Slider castingWindowSlider;
    [SerializeField] private Slider castingLimitSlider;
    [SerializeField] private Color castColorOne;
    [SerializeField] private Color castColorTwo;
    [SerializeField] private float castLerpSpeed;
    private Coroutine castingSliderCoroutine;

    [SerializeField] private List<GameObject> healthBarDecor = new List<GameObject>();
    [SerializeField] private List<float> decorPercentages = new List<float>();
    private Coroutine[] decorCoroutines;
    private bool[] decorStates;


    [Header("Ultimate Bar UI")]
    [SerializeField] private GameObject ultimateWhiteScreen;
    [SerializeField] private GameObject ultimateBarHolder;
    [SerializeField] private TextMeshProUGUI ultimateText;
    [SerializeField] private Slider ultimateSlider;
    [SerializeField] private AnimationCurve ultimateSliderAnimCurve;
    [SerializeField] private float ultimateSliderAnimateTime = .5f;
    private Coroutine ultimateBarAnimateCoroutine;

    [Header("Popup Bar")]
    [SerializeField] private CanvasGroup popupCanvasGroup;
    [SerializeField] private TextMeshProUGUI popupText;
    [SerializeField] private AnimationCurve popupAlphaAnimCurve;
    [SerializeField] private float popupAlphaAnimateTime = .5f;
    private Coroutine popupAlphaAnimateCoroutine;

    [FoldoutGroup("Effect Popups")]
    [SerializeField] private GameObject effectPopupPrefab;

    [Header("Spell UI")]
    [SerializeField] private Transform spellHolderTransform;
    [SerializeField] private GameObject spellContainerPrefab;
    private List<SpellDisplay> spellContainers = new List<SpellDisplay>();
    [SerializeField] private GameObject crystalsCollectedText;
    [SerializeField] private GameObject ingredientText;

    [Header("Victory UI")]
    [SerializeField] private CanvasGroup victoryUI;
    [SerializeField] private RectTransform victoryBackground;
    [SerializeField] private AnimationCurve victoryBackgroundCurve;
    [SerializeField] private float victoryBackgroundTime = 2f;
    [SerializeField] private TextMeshProUGUI totalExperienceGainedText;
    [SerializeField] private TextMeshProUGUI totalDamageDealtText;
    [SerializeField] private TextMeshProUGUI totalDamageTakenText;
    [SerializeField] private TextMeshProUGUI totalCrystalsCollectedText;
    [SerializeField] private TextMeshProUGUI timeTakenText;
    [SerializeField] private GameObject returnText;
    private bool wantsToSkipVictory = false;

    [Header("Leveling Up")]
    [SerializeField] private float experienceGrantSpeed = .1f;
    [SerializeField] private AnimationCurve experienceGrantedSpeedCurve;
    [SerializeField] private TextMeshProUGUI experienceCountText;
    [SerializeField] private Slider levelUpProgressSlider;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private GameObject levelUpScreen;
    [SerializeField] private Animator levelUpAnimator;
    [SerializeField] private TextMeshProUGUI[] levelUpTexts;

    private int experienceEarned = 0;
    private int damageDealt = 0;
    private int damageTaken = 0;
    private int ingredientsCollected = 0;
    private int timeTaken = 0;

    [SerializeField] private float returnToOverworldTime = 5f;
    private CombatManager combatManager;

    private void OnEnable()
    {
        CombatPlayerStats.OnPlayerDamaged += UpdateHealthBar;
        DamageCrystal.OnCrystalCollected += UpdateUltimateBar;
        CombatManager.OnUltimateQueued += UpdateUltimateBar;
        CombatManager.OnCrystalsCleared += ClearSpellInfo;
        CombatManager.OnCrystalsManuallyCleared += ClearSpellInfo;

        CombatManager.OnSpellPrimed += EnableCastHealthWindow;
        CombatManager.OnSpellCast += DisableCastHealthWindow;
        CombatManager.OnSpellFail += DisableCastHealthWindow;

        EnemyStats.OnEffectApplied += CreateEffectPopup;
    }

    private void OnDestroy()
    {
        CombatPlayerStats.OnPlayerDamaged -= UpdateHealthBar;
        DamageCrystal.OnCrystalCollected -= UpdateUltimateBar;
        CombatManager.OnUltimateQueued -= UpdateUltimateBar;
        CombatManager.OnCrystalsCleared -= ClearSpellInfo;
        CombatManager.OnCrystalsManuallyCleared -= ClearSpellInfo;

        CombatManager.OnSpellPrimed -= EnableCastHealthWindow;
        CombatManager.OnSpellCast -= DisableCastHealthWindow;
        CombatManager.OnSpellFail -= DisableCastHealthWindow;

        EnemyStats.OnEffectApplied -= CreateEffectPopup;

        Instance = null;
    }

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(this.gameObject);

        decorCoroutines = new Coroutine[healthBarDecor.Count];
        decorStates = new bool[healthBarDecor.Count];
    }

    void Start()
    {
        combatCanvasAnimator = GetComponent<Animator>();

        combatManager = CombatManager.Instance;

        foreach(Spell s in combatManager.GetSpells())
        {
            SpellDisplay temp = Instantiate(spellContainerPrefab, spellHolderTransform).GetComponent<SpellDisplay>();
            temp.Init(s);
            spellContainers.Add(temp);
        }

        UpdateHealthBar(0, CombatManager.Instance?.GetPlayerDamagable());
        DisableCastHealthWindow();
        popupCanvasGroup.alpha = 0f;
        victoryUI.alpha = 0f;
        returnText.SetActive(false);
        levelUpScreen.SetActive(false);

        // Reset ultimate bar
        UpdateUltimateBar(null);
    }

    #region VICTORY_SEQUENCE
    public void VictoryCanvas(GameObject p, GameObject c, int exp, int damageD, int damageT, int ing, int time)
    {
        experienceEarned = exp;
        damageDealt = damageD;
        damageTaken = damageT;
        ingredientsCollected = ing;
        timeTaken = time;

        StartCoroutine(VictorySequence(p, c));
    }

    private IEnumerator VictorySequence(GameObject player, GameObject victoryCam)
    {
        // Allow brief period of movement after last enemy has died
        yield return new WaitForSeconds(1f);

        CombatManager.Instance?.InputHandler.DisableAllInput();
        Debug.Log("Player should not be able to move!");

        // Period to let player register they have won
        yield return new WaitForSeconds(2f);

        // Update Victory UI
        totalExperienceGainedText.SetText(experienceEarned.ToString());
        totalDamageDealtText.SetText(damageDealt.ToString());
        totalDamageTakenText.SetText(damageTaken.ToString());
        totalCrystalsCollectedText.SetText(ingredientsCollected.ToString());

        // Enable Victory UI
        combatCanvasAnimator.SetBool("CombatWon", true);

        yield return new WaitForSeconds(1.5f);

        // Disable other UI
        ToggleCombatUIVisibility(false);

        // Destroy old camera, create new one
        GameObject vCam = Instantiate(victoryCam);
        vCam.transform.parent = player.transform.GetChild(2).transform;
        vCam.transform.localPosition = new Vector3(.55f, .5f, 1.3f);
        vCam.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
        vCam.GetComponentInChildren<CinemachineCamera>().Priority = 99;

        // Calculate time
        int minutes = timeTaken / 60;
        int seconds = timeTaken % 60;

        string min = minutes.ToString();
        string sec = seconds.ToString();

        if(minutes < 10)
            min = "0" + min;
        if (seconds < 10)
            sec = "0" + sec;

        timeTakenText.SetText(min + ":" + sec);

        UpdateLevelProgress();

        // Allow level up bar to show
        float t = 0f;
        while(t < 3f)
        {
            if (wantsToSkipVictory)
                t = 3f;

            yield return null;
            t += Time.deltaTime;
        }

        // Grab current level
        int currentLevel = PlayerSession.PlayerData.CurrentLevel;
        BaseStats currentStats = Instantiate(PlayerSession.PlayerData.PlayerBaseStats);

        // Start granting EXP
        float minDuration = 2f;
        float durationMultiplier = 1.75f;

        float duration = minDuration +
            durationMultiplier * Mathf.Log(1 + experienceEarned);

        float elapsed = 0f;
        for (int i = 0; i < experienceEarned; i++)
        {
            PlayerSession.PlayerData.AddExperience(1);

            UpdateLevelProgress();

            if(!wantsToSkipVictory)
            {
                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / duration);

                // Ease out
                float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);

                int targetXP = Mathf.FloorToInt(
                    experienceEarned * easedProgress
                );

                int xpToGrant = targetXP - i;

                if (xpToGrant > 0)
                {
                    PlayerSession.PlayerData.AddExperience(xpToGrant);
                    i += xpToGrant;

                    UpdateLevelProgress();
                }

                yield return null;
            }
            else
            {
                int remainingExperience = experienceEarned - i - 1;
                PlayerSession.PlayerData.AddExperience(remainingExperience);
                UpdateLevelProgress();
                break;
            }
        }

        if(PlayerSession.PlayerData.CurrentLevel > currentLevel)
        {
            // Enable level up screen
            EnableLevelUpScreen(currentLevel, currentStats);
        }
        else
        {
            CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed += ReturnToOverworld;

            returnText.SetActive(true);
        }

        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed -= SkipVictoryAnim;
    }

    private void UpdateLevelProgress()
    {
        levelUpProgressSlider.value = (PlayerSession.PlayerData.CurrentExperience /
                (float)PlayerSession.PlayerData.ExperienceRequired);

        experienceCountText.SetText($"{PlayerSession.PlayerData.CurrentExperience} / " +
            $"{PlayerSession.PlayerData.ExperienceRequired}");

        levelText.SetText(PlayerSession.PlayerData.CurrentLevel.ToString());
    }

    private void ShowStat()
    {
        OnStatShow?.Invoke();
    }

    private void EnableUIInput()
    {
        CombatManager.Instance?.InputHandler.EnableUIInput();

        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed += SkipVictoryAnim;
    }

    private void SkipVictoryAnim(InputAction.CallbackContext c)
    {
        wantsToSkipVictory = true;
        combatCanvasAnimator.speed = 100f;
    }

    private void EnableLevelUpScreen(int oldLevel, BaseStats oldStats)
    {
        BaseStats newStats = PlayerSession.PlayerData.PlayerBaseStats;

        levelUpTexts[0].SetText(oldLevel.ToString());
        levelUpTexts[1].SetText(PlayerSession.PlayerData.CurrentLevel.ToString());

        levelUpTexts[2].SetText(oldStats.MaxHealth.ToString());
        levelUpTexts[3].SetText(newStats.MaxHealth.ToString());
        levelUpTexts[4].SetText(oldStats.Attack.ToString());
        levelUpTexts[5].SetText(newStats.Attack.ToString());
        levelUpTexts[6].SetText(oldStats.Defense.ToString());
        levelUpTexts[7].SetText(newStats.Defense.ToString());

        levelUpScreen.SetActive(true);

        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed += SkipLevelUpScreen;
        StartCoroutine(LevelUpScreenCoroutine());
    }

    private IEnumerator LevelUpScreenCoroutine()
    {
        yield return new WaitUntil(() => levelUpAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime >= .99f);

        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed -= SkipLevelUpScreen;
        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed += DisableLevelUpScreen;
    }

    private void SkipLevelUpScreen(InputAction.CallbackContext c)
    {
        levelUpAnimator.speed = 100f;
    }

    private void DisableLevelUpScreen(InputAction.CallbackContext context)
    {
        levelUpScreen.SetActive(false);

        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed -= DisableLevelUpScreen;
        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed += ReturnToOverworld;

        returnText.SetActive(true);
    }

    private void ReturnToOverworld(InputAction.CallbackContext c)
    {
        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed -= SkipVictoryAnim;
        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed -= DisableLevelUpScreen;
        CombatManager.Instance.InputHandler.PlayerInput.UI.Continue.performed -= ReturnToOverworld;

        StaticOverworldData.LoadingFromCombat = true;
        SceneManager.LoadScene("CyreneTestScene");

        // Unlock player mouse
        Cursor.lockState = CursorLockMode.None;
    }
    #endregion

    public void DefeatCanvas(GameObject p)
    {
        StartCoroutine(DefeatSequence(p));
    }

    private IEnumerator DefeatSequence(GameObject player)
    {
        // Allow brief period of movement after last enemy has died
        yield return new WaitForSeconds(1f);



        player.GetComponent<CombatMovement>().canMove = false;
        Debug.Log("Player should not be able to move!");

        // Period to let player register they have won
        yield return new WaitForSeconds(2f);

        // Disable other UI
        healthBarHolder.SetActive(false);
        ingredientText.SetActive(false);

        // Enable Victory UI
        victoryUI.alpha = 1f;

        // Destroy old camera, create new one
        Destroy(GameObject.FindGameObjectWithTag("MainCamera"));
        GameObject vCam = null;
        vCam.transform.parent = player.transform;
        vCam.transform.localPosition = new Vector3(2f, .3f, 4f);
        vCam.transform.localEulerAngles = new Vector3(0f, 180f, 0f);


        // Update Victory UI
        victoryUI.transform.GetChild(2).GetComponent<TextMeshProUGUI>().SetText("XP Earned: " + experienceEarned);
        victoryUI.transform.GetChild(3).GetComponent<TextMeshProUGUI>().SetText("Damage Dealt: " + damageDealt);
        victoryUI.transform.GetChild(4).GetComponent<TextMeshProUGUI>().SetText("Damage Taken: " + damageTaken);
        victoryUI.transform.GetChild(5).GetComponent<TextMeshProUGUI>().SetText("Ingredients Collected: " + ingredientsCollected);

        // Calculate time
        int minutes = timeTaken / 60;
        int seconds = timeTaken % 60;

        string min = minutes.ToString();
        string sec = seconds.ToString();
        if (minutes < 10)
        {
            min = "0" + min;
        }
        if (seconds < 10)
        {
            sec = "0" + sec;
        }


        victoryUI.transform.GetChild(6).GetComponent<TextMeshProUGUI>().SetText("Time Taken: " + min + ":" + sec);

        yield return new WaitForSeconds(returnToOverworldTime);

        StaticOverworldData.LoadingFromCombat = true;
        SceneManager.LoadScene("CyreneTestScene");
        
        // Unlock player mouse
        Cursor.lockState = CursorLockMode.None;
        yield return null;
    }

    #region HEALTH_BAR
    private void UpdateHealthBar(int damage, IDamagable player)
    {
        //healthbarImage.material.SetFloat(MASK_PERCENT, (float)player.Stats.CurrentHealth / (float)player.Stats.MaxHealth);

        float currentHealthPercentage = (float)player.Stats.CurrentHealth / player.Stats.MaxHealth;

        healthSlider.value = currentHealthPercentage;

        // Check if we are casting
        if (castingWindowSlider.value > 0)
        {
            castingWindowSlider.value = currentHealthPercentage;
        }

        currentHealthText.text = $"{player.Stats.CurrentHealth}/";
        maxHealthText.text = player.Stats.MaxHealth.ToString();

        // TODO CYRENE: Figure out a better way to set damageSlider.value to healthSlider.value
        // when combat starts
        if (damage == 0)
        {
            Debug.Log(currentHealthPercentage);
            CalculateDecorState(currentHealthPercentage, true);
            damageSlider.value = player.Stats.CurrentHealth / (float)player.Stats.MaxHealth;
            return;
        }

        CalculateDecorState(currentHealthPercentage, false);

        if (damageBarAnimateCoroutine != null)
            StopCoroutine(damageBarAnimateCoroutine);

        damageBarAnimateCoroutine = StartCoroutine(
            AnimateDamageBar(player.Stats.CurrentHealth / (float)player.Stats.MaxHealth));
    }

    private IEnumerator AnimateDamageBar(float toPercent)
    {
        float currVal = damageSlider.value;
        float progress = 0f;

        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / damageSliderAnimateTime;

            damageSlider.value = Mathf.Lerp(currVal, toPercent, damageSliderAnimCurve.Evaluate(progress));
        }

        damageBarAnimateCoroutine = null;
    }

    private void CalculateDecorState(float currentHealthPercent, bool immediate)
    {
        for (int i = decorPercentages.Count - 1; i >= 0; i--)
        {
            if(immediate)
            {
                decorCoroutines[i] = StartCoroutine(ScaleDecor(healthBarDecor[i],
                    currentHealthPercent >= decorPercentages[i], immediate));

                decorStates[i] = currentHealthPercent >= decorPercentages[i];
                continue;
            }

            if(currentHealthPercent >= decorPercentages[i] != decorStates[i])
            {
                decorStates[i] = currentHealthPercent >= decorPercentages[i];

                if (decorCoroutines[i] != null)
                    StopCoroutine(decorCoroutines[i]);

                decorCoroutines[i] = StartCoroutine(ScaleDecor(healthBarDecor[i],
                    currentHealthPercent >= decorPercentages[i], immediate));
            }
        }
    }

    private IEnumerator ScaleDecor(GameObject decor, bool scaleUp, bool immediate)
    {
        if(immediate)
        {
            decor.transform.localScale = Vector3.one * (scaleUp ? 1f : 0f);
            yield break;
        }    

        float fromScale = decor.transform.localScale.x;
        float toScale = scaleUp ? 1f : 0f;

        float progress = 0f;

        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / 1f;

            decor.transform.localScale = Mathf.Lerp(fromScale, toScale, progress) * Vector3.one;
            decor.transform.Rotate(0f, 0f, Time.deltaTime * 250f);
        }
    }

    private void EnableCastHealthWindow(Spell spell)
    {
        float currentHealth = healthSlider.value;

        Debug.Log(spell.SpellHealthThreshold);

        castingWindowSlider.value = currentHealth;
        castingLimitSlider.value = Mathf.Clamp01(currentHealth - spell.SpellHealthThreshold);

        castingSliderCoroutine = StartCoroutine(AnimateCastWindow());
    }

    private IEnumerator AnimateCastWindow()
    {
        Image castWindowImage = castingWindowSlider.GetComponentInChildren<Image>();

        float elapsed = 0f;
        while(true)
        {
            yield return null;

            elapsed += Time.deltaTime;
            castWindowImage.color = Color.Lerp(castColorOne, castColorTwo, Mathf.Sin(elapsed * castLerpSpeed));
        }
    }

    private void DisableCastHealthWindow()
    {
        if (castingSliderCoroutine != null)
        {
            StopCoroutine(castingSliderCoroutine);
            castingSliderCoroutine = null;
        }

        castingWindowSlider.value = 0f;
        castingLimitSlider.value = 0f;
    }
    #endregion

    private void UpdateUltimateBar(CombatCrystal ingredient) { UpdateUltimateBar(); }

    private void UpdateUltimateBar()
    {
        if (CombatManager.resonanceCharge < CombatManager.resonanceChargeMax)
            ultimateText.text = $"Resonance: {CombatManager.resonanceCharge} / {CombatManager.resonanceChargeMax}";
        else
            ultimateText.text = $"Resonance: PRIMED";

        if (ultimateBarAnimateCoroutine != null)
            StopCoroutine(ultimateBarAnimateCoroutine);

        ultimateBarAnimateCoroutine = StartCoroutine(
            AnimateUltimateBar((float)CombatManager.resonanceCharge / CombatManager.resonanceChargeMax));
    }

    private IEnumerator AnimateUltimateBar(float toPercent)
    {
        float currVal = ultimateSlider.value;
        float progress = 0f;

        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / ultimateSliderAnimateTime;

            ultimateSlider.value = Mathf.Lerp(currVal, toPercent, ultimateSliderAnimCurve.Evaluate(progress));
        }

        ultimateBarAnimateCoroutine = null;
    }

    public void SetSpellCooldown(Spell spell, int index)
    {
        spellContainers[index].DisplayCooldown(spell.SpellCooldown);
    }
    
    public void SetPopup(string text, float textDisplayTime)
    {
        popupText.text = text;

        if(popupAlphaAnimateCoroutine != null)
            StopCoroutine(popupAlphaAnimateCoroutine);

        popupAlphaAnimateCoroutine = StartCoroutine(AnimatePopupAlpha(true, textDisplayTime));
    }

    public void HideCurrentPopup()
    {
        if (popupAlphaAnimateCoroutine != null)
            StopCoroutine(popupAlphaAnimateCoroutine);

        popupAlphaAnimateCoroutine = StartCoroutine(AnimatePopupAlpha(false));
    }

    private IEnumerator AnimatePopupAlpha(bool becomeVisible, float textDisplayTime = 0f)
    {
        float progress = 0f;
        float startAlpha = becomeVisible ? 0f : 1f;
        float toAlpha = becomeVisible ? 1f : 0f;

        while (progress < 1f)
        {
            yield return null;

            progress += Time.deltaTime / ultimateSliderAnimateTime;

            popupCanvasGroup.alpha = Mathf.Lerp(startAlpha, toAlpha, popupAlphaAnimCurve.Evaluate(progress));
        }

        yield return GameFlowUtility.WaitForGameplaySeconds(textDisplayTime);

        if (becomeVisible)
            popupAlphaAnimateCoroutine = StartCoroutine(AnimatePopupAlpha(false));
        else
            popupAlphaAnimateCoroutine = null;
    }

    public void ToggleCombatUIVisibility(bool val)
    {
        combatCanvasGroup.alpha = val ? 1f : 0f;
    }

    public void ClearSpellInfo()
    {
        crystalsCollectedText.GetComponent<TextMeshProUGUI>().text = "";
    }

    public TextMeshProUGUI GetSubtitles()
    {
        return crystalsCollectedText.GetComponent<TextMeshProUGUI>();
    }

    public CanvasGroup GetUltimateScreen()
    {
        return ultimateWhiteScreen.GetComponent<CanvasGroup>();
    }

    private void CreateEffectPopup(IEffect<IDamagable> effect, GameObject combatent)
    {
        GameObject effectPopup = CombatObjectPool.Instance.GetPooledObject(effectPopupPrefab);
        effectPopup.GetComponent<EffectPopup>().Initialize(effect);

        effectPopup.transform.position = combatent.transform.position;
    }

    private void OnValidate()
    {
        if(decorPercentages.Count > healthBarDecor.Count)
        {
            decorPercentages.RemoveRange(healthBarDecor.Count, decorPercentages.Count);
        }
    }
}
