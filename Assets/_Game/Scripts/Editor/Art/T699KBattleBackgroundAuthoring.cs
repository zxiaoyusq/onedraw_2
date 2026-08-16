using System;
using System.IO;
using System.Linq;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor.AssetRegistry;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityObject = UnityEngine.Object;

namespace OneStrokeDemon.Editor.Art
{
    /// <summary>导入T699K主视觉背景，只刷新Background Atlas并绑定Canonical Registry。</summary>
    public static class T699KBattleBackgroundAuthoring
    {
        public const string AssetKey = "bg_twilight_forest_scroll";
        public const string TexturePath =
            "Assets/_Game/Art/Backgrounds/bg_twilight_forest_scroll.png";

        [MenuItem("One Stroke Demon/Art/Create or Repair T699K Battle Background")]
        public static void CreateOrRepair()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureImporter();
            RebuildBackgroundAtlas();
            BindCanonicalRegistry();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            AssetRegistryLoadSummary summary = AssetRegistryEditorValidator.ValidateCanonical();
            Debug.Log(
                $"T699K_BACKGROUND_AUTHORING_PASS texture={TexturePath} " +
                $"atlas={T630ArtAssetPaths.BackgroundAtlas} {summary.ToLogMessage()}");
        }

        private static void ConfigureImporter()
        {
            if (!File.Exists(TexturePath))
            {
                throw new FileNotFoundException("T699K background source is missing.", TexturePath);
            }

            var importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"TextureImporter is missing for '{TexturePath}'.");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.compressionQuality = 100;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
        }

        private static void RebuildBackgroundAtlas()
        {
            UnityObject[] textures = Directory
                .GetFiles("Assets/_Game/Art/Backgrounds", "*.png", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => AssetDatabase.LoadAssetAtPath<Texture2D>(path))
                .Cast<UnityObject>()
                .ToArray();
            if (textures.Length == 0 || textures.Any(texture => texture == null))
            {
                throw new InvalidOperationException("Background Atlas has missing Texture2D inputs.");
            }

            var atlas = new SpriteAtlasAsset();
            atlas.SetIsVariant(false);
            atlas.Add(textures);
            SpriteAtlasAsset.Save(atlas, T630ArtAssetPaths.BackgroundAtlas);

            var importer = AssetImporter.GetAtPath(T630ArtAssetPaths.BackgroundAtlas) as SpriteAtlasImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Background SpriteAtlasImporter is missing.");
            }

            importer.includeInBuild = true;
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                enableAlphaDilation = true,
                enableRotation = false,
                enableTightPacking = true,
                padding = 4,
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                anisoLevel = 0,
                filterMode = FilterMode.Bilinear,
                generateMipMaps = false,
                readable = false,
                sRGB = true,
            };
            importer.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform",
                overridden = false,
                maxTextureSize = 4096,
                format = TextureImporterFormat.Automatic,
                textureCompression = TextureImporterCompression.CompressedHQ,
                compressionQuality = 100,
                crunchedCompression = false,
                allowsAlphaSplitting = false,
            });
            importer.SaveAndReimport();
        }

        private static void BindCanonicalRegistry()
        {
            AssetRegistryAuthoring.CreateOrRepairCanonicalRegistry();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexturePath);
            if (sprite == null)
            {
                throw new InvalidOperationException($"Imported Sprite is missing at '{TexturePath}'.");
            }

            AssetRegistrySO registry = AssetDatabase.LoadAssetAtPath<AssetRegistrySO>(
                AssetRegistryPaths.CanonicalRegistry);
            AssetRegistryEntry[] entries = registry.Entries
                .Select(entry => string.Equals(entry.AssetKey, AssetKey, StringComparison.Ordinal)
                    ? new AssetRegistryEntry(AssetKey, sprite)
                    : entry)
                .ToArray();
            if (entries.Count(entry => string.Equals(entry.AssetKey, AssetKey, StringComparison.Ordinal)) != 1)
            {
                throw new InvalidOperationException($"Registry must contain exactly one '{AssetKey}' entry.");
            }

            registry.ReplaceEntriesForEditor(entries);
            EditorUtility.SetDirty(registry);
        }
    }
}
