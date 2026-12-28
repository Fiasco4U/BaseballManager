using System.IO;
using UnityEditor;
using UnityEngine;

public class DotImporter : AssetPostprocessor
{
    const string DotPath = "Assets/Project/Sprites/Dot/";
    const string FramePrefix = "frame_";
    static readonly string[] FullRectPrefixes = { "frame_", "mark_", "field_", "view_crowd" };
    const float PixelsPerUnit = 0.25f;
    const float Border = 4f;
    const int MaxSize = 256;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(DotPath))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
        TextureImporterSettings settings = new TextureImporterSettings();

        importer.ReadTextureSettings(settings);

        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = PixelsPerUnit;
        settings.spriteMeshType = IsFullRect(Path.GetFileName(assetPath)) ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
        settings.spriteGenerateFallbackPhysicsOutline = false;
        settings.filterMode = FilterMode.Point;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        settings.readable = false;
        settings.npotScale = TextureImporterNPOTScale.None;

        if (Path.GetFileName(assetPath).StartsWith(FramePrefix))
        {
            settings.spriteBorder = new Vector4(Border, Border, Border, Border);
        }

        importer.SetTextureSettings(settings);

        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = MaxSize;
    }

    bool IsFullRect(string name)
    {
        for (int i = 0; i < FullRectPrefixes.Length; i++)
        {
            if (name.StartsWith(FullRectPrefixes[i]))
            {
                return true;
            }
        }

        return false;
    }
}
