public class WorldStateManager
{
    private static WorldStateManager _instance;

    public static WorldStateManager Instance
    {
        get
        {
            if (_instance == null)
                _instance = new WorldStateManager();

            return _instance;
        }
    }

    private WorldStateSaveData worldState = new();

    private WorldStateManager() { }

    public void ResetState()
    {
        worldState = new WorldStateSaveData();
    }

    // Update or create a state flag
    public void SetFlag(string objectID, string key, bool value)
    {
        WorldObjectSaveData obj = GetObjectData(objectID);

        WorldStateFlag flag = obj.Flags.Find(x => x.Key == key);

        if (flag == null)
        {
            flag = new WorldStateFlag { Key = key };
            obj.Flags.Add(flag);
        }

        flag.Value = value;
    }

    // Retrieve a state flag
    public bool GetFlag(string objectID, string key, bool defaultValue = false)
    {
        WorldObjectSaveData obj = worldState.Objects.Find(x => x.ID == objectID);

        if (obj == null)
            return defaultValue;

        WorldStateFlag flag = obj.Flags.Find(x => x.Key == key);

        return flag != null ? flag.Value : defaultValue;
    }

    private WorldObjectSaveData GetObjectData(string objectID)
    {
        WorldObjectSaveData obj = worldState.Objects.Find(x => x.ID == objectID);

        if (obj == null)
        {
            obj = new WorldObjectSaveData { ID = objectID };
            worldState.Objects.Add(obj);
        }

        return obj;
    }

    public WorldStateSaveData GetSaveData()
    {
        return worldState;
    }

    public void LoadState(WorldStateSaveData data)
    {
        worldState = data ?? new WorldStateSaveData();
    }
}