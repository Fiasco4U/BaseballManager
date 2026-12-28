using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

public class ResourceMgr : Singleton<ResourceMgr>
{
    Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    Dictionary<string, GameObject> effects = new Dictionary<string, GameObject>();
    Dictionary<string, SpriteAtlas> atlases = new Dictionary<string, SpriteAtlas>();
    Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    Dictionary<string, AudioSource> fx = new Dictionary<string, AudioSource>();
    Dictionary<string, float> fxTimes = new Dictionary<string, float>();
    Dictionary<string, float> fxVolumes = new Dictionary<string, float>();
    float bgmVolume;
    AudioSource bgm;
    string bgmKey;

    const float FXInterval = 0.05f;

    public GameObject GetPrefab(string type, string key)
    {
        string path = string.Format("Prefabs/{0}/{1}", type, key);

        if (!prefabs.ContainsKey(path))
        {
            prefabs.Add(path, Resources.Load<GameObject>(path));
        }

        return Instantiate(prefabs[path]);
    }

    public GameObject GetEffect(string type, string key)
    {
        string path = string.Format("Effects/{0}/{1}", type, key);

        if (!effects.ContainsKey(path))
        {
            effects.Add(path, Resources.Load<GameObject>(path));
        }

        return Instantiate(effects[path]);
    }

    public Sprite GetSprite(string type, string key)
    {
        string path = string.Format("Atlas/{0}", type);
        string spritePath = string.Format("{0}/{1}", path, key);

        if (!sprites.ContainsKey(spritePath))
        {
            if (!atlases.ContainsKey(path))
            {
                atlases.Add(path, Resources.Load<SpriteAtlas>(path));
            }

            sprites.Add(spritePath, atlases[path].GetSprite(key));
        }

        return sprites[spritePath];
    }

    public void PlayBGM(string key)
    {
        if (bgmKey == key)
        {
            return;
        }

        if (bgm != null)
        {
            Destroy(bgm.gameObject);
        }

        bgm = Instantiate(Resources.Load<GameObject>(string.Format("Sounds/BGM/{0}", key)), transform).GetComponent<AudioSource>();
        bgm.name = key;
        bgmKey = key;
        bgmVolume = bgm.volume;

        UpdateVolume();

        bgm.Play();
    }

    public void UpdateVolume()
    {
        if (bgm != null)
        {
            bgm.volume = bgmVolume * OptionData.GetBgmVolume();
        }
    }

    public void PlayFX(string key)
    {
        string path = string.Format("Sounds/FX/{0}", key);

        if (!fx.ContainsKey(path))
        {
            GameObject obj = Instantiate(Resources.Load<GameObject>(path), transform);

            obj.name = key;

            fx.Add(path, obj.GetComponent<AudioSource>());
            fxTimes.Add(path, -FXInterval);
            fxVolumes.Add(path, fx[path].volume);
        }

        if (Time.unscaledTime - fxTimes[path] < FXInterval)
        {
            return;
        }

        fxTimes[path] = Time.unscaledTime;

        fx[path].volume = fxVolumes[path] * OptionData.GetFxVolume();

        fx[path].Stop();
        fx[path].Play();
    }

    public void StopFX()
    {
        foreach (AudioSource source in fx.Values)
        {
            source.Stop();
        }
    }
}
