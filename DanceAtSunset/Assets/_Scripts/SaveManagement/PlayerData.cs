using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// All pertinant stat information for the player. This includes
/// combat stats, expereince, level, gold, and other numbered
/// stats. This does not include things such as inventory, or
/// equipment status (ie: does not save what items are equiped).
/// </summary>
[Serializable]
public class PlayerData
{
    [Header("Base Stats")]
    public BaseStats PlayerBaseStats;

    [Header("Spells")]
    public List<int> EquippedSpellIDs = new List<int>();
    public List<int> KnownSpellIDs = new List<int>();

    [Header("Leveling Fields")]
    public int CurrentLevel = 1;
    public int CurrentExperience = 0;
    public int ExperienceRequired => LevelManager.GetRequiredExperience(CurrentLevel);

    [Header("Gold")]
    public int Gold = 0;

    [Header("Achievement Statistics")]
    public int TotalPlayTime = 0;

    [Header("Events")]
    public static Action<int> OnExperienceGained;
    public static Action<int, LevelUpRewards> OnPlayerLevelUp;

    public PlayerData() { PlayerBaseStats = new BaseStats(937, 937, 5, 5); EquippedSpellIDs.Add(0); EquippedSpellIDs.Add(1); EquippedSpellIDs.Add(5); }

    public PlayerData(BaseStats baseStats, List<int> equippedSpells, List<int> knownSpells, int CurrentLevel = 1, int CurrentExperience = 0, int Gold = 0, int TotalPlayTime = 0)
    {
        PlayerBaseStats = new BaseStats(baseStats);

        this.EquippedSpellIDs = new List<int>(equippedSpells);
        this.KnownSpellIDs = new List<int>(knownSpells);

        this.CurrentLevel = CurrentLevel;
        this.CurrentExperience = CurrentExperience;

        this.Gold = Gold;

        this.TotalPlayTime = TotalPlayTime;
    }

    public void FullHeal()
    {
        SetHealth(PlayerBaseStats.MaxHealth);
    }

    public void SetHealth(int currentHealth)
    {
        PlayerBaseStats.CurrentHealth = currentHealth;
    }

    public void ModifyHealth(int amount)
    {
        PlayerBaseStats.CurrentHealth += amount;
    }

    public void ModifyAttack(int amount)
    {
        PlayerBaseStats.Attack += amount;
    }

    public void ModifyDefense(int amount)
    {
        PlayerBaseStats.Defense += amount;
    }

    public void ModifyMaxHealth(int amount)
    {
        PlayerBaseStats.MaxHealth += amount;
    }

    public void AddExperience(int experience, bool fireEvent = true)
    {
        if(fireEvent)
            OnExperienceGained?.Invoke(experience);

        CurrentExperience += experience;

        while(CurrentExperience >= ExperienceRequired)
        {
            // Level up!
            CurrentExperience -= ExperienceRequired;
            CurrentLevel++;

            // Grant rewards
            LevelUpRewards levelUpRewards = LevelManager.GetLevelUpRewards();
            PlayerBaseStats.MaxHealth += levelUpRewards.HealthGrowth;
            PlayerBaseStats.CurrentHealth += levelUpRewards.HealthGrowth;
            PlayerBaseStats.Attack += levelUpRewards.AttackGrowth;
            PlayerBaseStats.Defense += levelUpRewards.DefenseGrowth;

            OnPlayerLevelUp?.Invoke(CurrentLevel, levelUpRewards);
        }
    }

    public void ModifyGold(int amount)
    {
        Gold += amount;
    }

    public void AddPlayTime(int time) { TotalPlayTime += time; }
}