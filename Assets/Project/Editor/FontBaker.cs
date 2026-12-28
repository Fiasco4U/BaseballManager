using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class FontBaker : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    const string FontPath = "Assets/Project/Fonts/Galmuri11 Bold.asset";
    const string CsvPath = "Assets/Resources/CSV";
    const int DynamicAtlasSize = 512;

    static readonly int[] AtlasWidths = { 256, 512, 512 };
    static readonly int[] AtlasHeights = { 256, 256, 512 };

    public int callbackOrder
    {
        get
        {
            return 100;
        }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        Bake();

        EditorApplication.delayCall += Restore;
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        Restore();
    }

    [MenuItem("BaseballManager/Fonts/Bake Static")]
    public static void Bake()
    {
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        string characters = GetCharacters();
        int last = AtlasWidths.Length - 1;

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.isMultiAtlasTexturesEnabled = false;

        SetAtlasSize(fontAsset, AtlasWidths[last], AtlasHeights[last]);

        fontAsset.ClearFontAssetData(true);
        fontAsset.TryAddCharacters(characters, out string missing);

        for (int i = 0; i < missing.Length; i++)
        {
            characters = characters.Replace(missing[i].ToString(), "");
        }

        for (int i = 0; i < AtlasWidths.Length; i++)
        {
            SetAtlasSize(fontAsset, AtlasWidths[i], AtlasHeights[i]);

            fontAsset.ClearFontAssetData(true);

            if (fontAsset.TryAddCharacters(characters))
            {
                break;
            }
        }

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
        fontAsset.atlasTexture.filterMode = FilterMode.Point;

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();

        Debug.Log(string.Format("FONT_BAKE {0} characters, atlas {1}x{2}, missing {3}", characters.Length, fontAsset.atlasWidth, fontAsset.atlasHeight, missing.Length));
    }

    [MenuItem("BaseballManager/Fonts/Restore Dynamic")]
    public static void Restore()
    {
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        if (fontAsset.atlasPopulationMode == AtlasPopulationMode.Dynamic)
        {
            return;
        }

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.isMultiAtlasTexturesEnabled = false;

        SetAtlasSize(fontAsset, DynamicAtlasSize, DynamicAtlasSize);

        fontAsset.ClearFontAssetData(true);
        fontAsset.atlasTexture.filterMode = FilterMode.Point;

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
    }

    static string GetCharacters()
    {
        HashSet<char> characters = new HashSet<char>();

        for (char c = ' '; c <= '~'; c++)
        {
            characters.Add(c);
        }

        string[] files = Directory.GetFiles(CsvPath, "*.csv");

        for (int i = 0; i < files.Length; i++)
        {
            string text = File.ReadAllText(files[i]);

            for (int j = 0; j < text.Length; j++)
            {
                if (text[j] > '~')
                {
                    characters.Add(text[j]);
                }
            }
        }

        StringBuilder result = new StringBuilder();

        foreach (char c in characters)
        {
            result.Append(c);
        }

        return result.ToString();
    }

    static void SetAtlasSize(TMP_FontAsset fontAsset, int width, int height)
    {
        SerializedObject so = new SerializedObject(fontAsset);

        so.FindProperty("m_AtlasWidth").intValue = width;
        so.FindProperty("m_AtlasHeight").intValue = height;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
