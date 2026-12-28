using System;
using System.IO;
using UnityEngine;

public class SaveMgr : Singleton<SaveMgr>
{
    const int Version = 15;
    const string FileName = "save.json";
    const string TempName = "save.tmp";

    SaveFile file = new SaveFile();
    bool changed;
    bool locked;

    public bool Load()
    {
        string path = GetPath(FileName);

        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            SaveFile loaded = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));

            if (loaded == null || loaded.version != Version || loaded.teams.Count != TeamData.GetKeys().Count)
            {
                return false;
            }

            PlayerData.SetSave(loaded);
            TeamData.SetSave(loaded);
            SeasonData.SetSave(loaded);
            PostData.SetSave(loaded);
            DraftData.SetSave(loaded);
            AgentData.SetSave(loaded);
            HistoryData.SetSave(loaded);
            LeagueMgr.instance.SetRandomState(loaded.randomState);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(string.Format("SAVE load failed: {0}", exception.Message));

            return false;
        }

        changed = false;

        return true;
    }

    public void Save()
    {
        if (locked || !SeasonData.IsCreated())
        {
            return;
        }

        file.version = Version;
        file.randomState = LeagueMgr.instance.GetRandomState();

        PlayerData.GetSave(file);
        TeamData.GetSave(file);
        SeasonData.GetSave(file);
        PostData.GetSave(file);
        DraftData.GetSave(file);
        AgentData.GetSave(file);
        HistoryData.GetSave(file);

        try
        {
            string path = GetPath(FileName);
            string temp = GetPath(TempName);

            File.WriteAllText(temp, JsonUtility.ToJson(file));

            if (File.Exists(path))
            {
                File.Replace(temp, path, null);
            }
            else
            {
                File.Move(temp, path);
            }

            changed = false;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(string.Format("SAVE write failed: {0}", exception.Message));

            ToastMgr.instance.Show("SAVE_TXT_FAIL");
        }
    }

    public void SetChanged()
    {
        changed = true;
    }

    public void SaveChanged()
    {
        if (changed)
        {
            Save();
        }
    }

    public void SetLocked(bool locked)
    {
        this.locked = locked;
    }

    string GetPath(string fileName)
    {
        return Path.Combine(Application.persistentDataPath, fileName);
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            SaveChanged();
        }
    }

    void OnApplicationQuit()
    {
        SaveChanged();
    }
}
