using UnityEngine;

public static class OptionData
{
    const string BgmKey = "BgmVolume";
    const string FxKey = "FxVolume";

    static bool loaded;
    static int bgm;
    static int fx;

    static void Load()
    {
        if (loaded)
        {
            return;
        }

        loaded = true;
        bgm = Mathf.Clamp(PlayerPrefs.GetInt(BgmKey, ConstValue.GetInt("VolumeDefault")), 0, GetStepCnt());
        fx = Mathf.Clamp(PlayerPrefs.GetInt(FxKey, ConstValue.GetInt("VolumeDefault")), 0, GetStepCnt());
    }

    public static int GetStepCnt()
    {
        return ConstValue.GetInt("VolumeStep");
    }

    public static int GetBgmStep()
    {
        Load();

        return bgm;
    }

    public static int GetFxStep()
    {
        Load();

        return fx;
    }

    public static float GetBgmVolume()
    {
        return (float)GetBgmStep() / GetStepCnt();
    }

    public static float GetFxVolume()
    {
        return (float)GetFxStep() / GetStepCnt();
    }

    public static void SetBgmStep(int step)
    {
        Load();

        bgm = Mathf.Clamp(step, 0, GetStepCnt());

        PlayerPrefs.SetInt(BgmKey, bgm);
        PlayerPrefs.Save();
    }

    public static void SetFxStep(int step)
    {
        Load();

        fx = Mathf.Clamp(step, 0, GetStepCnt());

        PlayerPrefs.SetInt(FxKey, fx);
        PlayerPrefs.Save();
    }
}
