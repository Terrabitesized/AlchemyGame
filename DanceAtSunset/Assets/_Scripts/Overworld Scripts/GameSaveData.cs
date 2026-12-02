using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GameSaveData
{
    public int saveVersion = 1;

    public PlayerStatSaveData PlayerStats = new PlayerStatSaveData();
    public SceneSaveData SceneStats = new SceneSaveData();

    public SpellSaveData SpellData = new SpellSaveData();

    public LevelSaveData Level = new LevelSaveData();

    public InventorySaveData Inventory = new InventorySaveData();

    public QuestSaveData Quests = new QuestSaveData();

    public WorldStateSaveData WorldState = new WorldStateSaveData();
}

/**
 * Any data relevant to the playerStats.
 */

[Serializable]
public class PlayerStatSaveData
{
    [Header("Base Stats")]
    public int maxHealth;
    public int currentHealth;
    public int attack;
    public int defense;

    [Header("Level Stats")]
    public int level;
    public int exp;
    public int maxExp;

    public int Gold;

    public int totalPlayTime;
}

[Serializable]
public class SceneSaveData
{
    public string sceneName;
    public Vector3Serializable PlayerPosition;
}

[Serializable]
public class LevelSaveData
{
    public int level;
    public int currentExperience;
}

[Serializable]
public class InventorySaveData
{
    public int Gold;
}

[Serializable]
public class SpellSaveData
{
    public List<int> EquippedSpells = new List<int>();
    public List<int> KnownSpells = new List<int>();
}

[Serializable]
public class QuestSaveData
{
    public List<QuestInstanceSaveData> ActiveQuests = new List<QuestInstanceSaveData>();
    public List<int> CompletedQuests = new List<int>();
}

[Serializable]
public class QuestInstanceSaveData
{
    public int QuestID;
    public List<int> ObjectiveProgress = new();
}

[Serializable]
public class WorldStateSaveData
{
    public List<WorldObjectSaveData> Objects = new();
}

[Serializable]
public class WorldObjectSaveData
{
    public string ID;
    public List<WorldStateFlag> Flags = new();
}

[Serializable]
public class WorldStateFlag
{
    public string Key;
    public bool Value;
}