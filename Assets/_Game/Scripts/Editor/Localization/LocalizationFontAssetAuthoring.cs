using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace OneStrokeDemon.Editor.Localization
{
    // 定义 LocalizationFontAssetAuthoring 的编辑器工具职责，集中管理资源生成、验证或构建入口。
    public static class LocalizationFontAssetAuthoring
    {
        public const string SourceFontPath =
            "Assets/_Game/Art/UI/Fonts/OneStrokeDemonUI-Regular.ttf";
        public const string CharacterSetPath =
            "Assets/_Game/Art/UI/Fonts/OneStrokeDemonUI.charset.txt";
        public const string PrimaryFontPath =
            "Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Latin SDF.asset";
        public const string ChineseFallbackFontPath =
            "Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Chinese SDF.asset";
        public const string TmpSettingsPath =
            "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        [MenuItem("One Stroke Demon/Localization/Rebuild TMP Font Assets")]
        // 处理 RebuildFromMenu 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        public static void RebuildFromMenu()
        {
            BuildAssets();
        }

        // 构建 BuildForCommandLine 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        public static void BuildForCommandLine()
        {
            BuildAssets();
        }

        // 构建 BuildAssets 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        public static void BuildAssets()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (sourceFont == null)
            {
                throw new InvalidOperationException(
                    $"T610 source font is missing or not imported: {SourceFontPath}");
            }

            string characterText = File.ReadAllText(CharacterSetPath).TrimEnd('\r', '\n');
            uint[] allCharacters = EnumerateCodePoints(characterText).Distinct().OrderBy(value => value).ToArray();
            uint[] primaryCharacters = allCharacters
                .Where(value => value >= 0x20 && (value <= 0x7E || value == 0xA0))
                .ToArray();
            uint[] fallbackCharacters = allCharacters
                .Where(value => value > 0x7E && value != 0xA0)
                .ToArray();
            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (primaryCharacters.Length != 96 || fallbackCharacters.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Unexpected T610 character partition: primary={primaryCharacters.Length}, " +
                    $"fallback={fallbackCharacters.Length}.");
            }

            EnsureTmpEssentialResources();
            EnsureDirectory(Path.GetDirectoryName(PrimaryFontPath));
            TMP_FontAsset fallback = BuildStaticFontAsset(
                sourceFont,
                ChineseFallbackFontPath,
                "OneStrokeDemon UI Chinese SDF",
                fallbackCharacters,
                samplingPointSize: 48,
                atlasPadding: 4,
                atlasWidth: 1024,
                atlasHeight: 1024);
            TMP_FontAsset primary = BuildStaticFontAsset(
                sourceFont,
                PrimaryFontPath,
                "OneStrokeDemon UI Latin SDF",
                primaryCharacters,
                samplingPointSize: 42,
                atlasPadding: 4,
                atlasWidth: 512,
                atlasHeight: 512);
            primary.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(primary);

            ConfigureTmpSettings(primary, fallback);
            PruneUnusedTmpEssentialAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log(
                $"T610_FONT_ASSETS_READY primary={primaryCharacters.Length} " +
                $"fallback={fallbackCharacters.Length} total={allCharacters.Length} " +
                "atlases=512x512+1024x1024 static=true multiAtlas=false");
        }

        // 构建 BuildStaticFontAsset 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        private static TMP_FontAsset BuildStaticFontAsset(
            Font sourceFont,
            string assetPath,
            string assetName,
            uint[] characters,
            int samplingPointSize,
            int atlasPadding,
            int atlasWidth,
            int atlasHeight)
        {
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize,
                atlasPadding,
                GlyphRenderMode.SDFAA,
                atlasWidth,
                atlasHeight,
                AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: false);
            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (fontAsset == null)
            {
                throw new InvalidOperationException($"Unable to create TMP font asset: {assetPath}");
            }

            fontAsset.name = assetName;
            fontAsset.atlasTexture.name = assetName + " Atlas";
            fontAsset.material.name = assetName + " Material";
            bool added = fontAsset.TryAddCharacters(characters, out uint[] missingCharacters);
            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (!added || (missingCharacters != null && missingCharacters.Length > 0))
            {
                string missing = missingCharacters == null
                    ? "unknown"
                    : string.Join(", ", missingCharacters.Select(value => $"U+{value:X4}"));
                UnityEngine.Object.DestroyImmediate(fontAsset.material);
                UnityEngine.Object.DestroyImmediate(fontAsset.atlasTexture);
                UnityEngine.Object.DestroyImmediate(fontAsset);
                throw new InvalidOperationException(
                    $"TMP atlas {assetPath} cannot fit or render all requested characters: {missing}");
            }

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            fontAsset.isMultiAtlasTexturesEnabled = false;
            // 新图集完整生成后才替换旧资产，避免容量或字形错误破坏上一份可用字体。
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null &&
                !AssetDatabase.DeleteAsset(assetPath))
            {
                UnityEngine.Object.DestroyImmediate(fontAsset.material);
                UnityEngine.Object.DestroyImmediate(fontAsset.atlasTexture);
                UnityEngine.Object.DestroyImmediate(fontAsset);
                throw new InvalidOperationException($"Unable to replace TMP font asset: {assetPath}");
            }

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        // 配置 ConfigureTmpSettings 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        private static void ConfigureTmpSettings(TMP_FontAsset primary, TMP_FontAsset fallback)
        {
            TMP_Settings settings = EnsureTmpSettingsExists();

            var serialized = new SerializedObject(settings);
            serialized.FindProperty("assetVersion").stringValue = "2";
            serialized.FindProperty("m_defaultFontAsset").objectReferenceValue = primary;
            serialized.FindProperty("m_defaultFontAssetPath").stringValue = "Fonts/";
            serialized.FindProperty("m_defaultFontSize").floatValue = 36f;
            serialized.FindProperty("m_missingGlyphCharacter").intValue = 0;
            serialized.FindProperty("m_warningsDisabled").boolValue = false;
            SerializedProperty fallbacks = serialized.FindProperty("m_fallbackFontAssets");
            fallbacks.arraySize = 1;
            fallbacks.GetArrayElementAtIndex(0).objectReferenceValue = fallback;
            serialized.FindProperty("m_defaultSpriteAsset").objectReferenceValue = null;
            serialized.FindProperty("m_defaultSpriteAssetPath").stringValue = string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        // 处理 PruneUnusedTmpEssentialAssets 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        private static void PruneUnusedTmpEssentialAssets()
        {
            AssetDatabase.DeleteAsset("Assets/TextMesh Pro/Fonts");
            AssetDatabase.DeleteAsset("Assets/TextMesh Pro/Resources/Fonts & Materials");

            const string shaderRoot = "Assets/TextMesh Pro/Shaders";
            var retained = new HashSet<string>(StringComparer.Ordinal)
            {
                shaderRoot + "/TMP_SDF-Mobile.shader",
                shaderRoot + "/TMPro_Properties.cginc",
            };
            string[] shaderGuids = AssetDatabase.FindAssets(string.Empty, new[] { shaderRoot });
            // 逐项处理资源或配置条目，保证生成与验证顺序稳定。
            foreach (string guid in shaderGuids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
                if (!AssetDatabase.IsValidFolder(assetPath) && !retained.Contains(assetPath))
                {
                    AssetDatabase.DeleteAsset(assetPath);
                }
            }
        }

        // 确保存在 EnsureTmpSettingsExists 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        private static TMP_Settings EnsureTmpSettingsExists()
        {
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (settings != null)
            {
                return settings;
            }

            throw new InvalidOperationException(
                $"TMP Essential Resources did not provide settings at {TmpSettingsPath}.");
        }

        // 确保存在 EnsureTmpEssentialResources 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        private static void EnsureTmpEssentialResources()
        {
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            Shader distanceField = Shader.Find("TextMeshPro/Mobile/Distance Field");
            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (settings == null || distanceField == null)
            {
                UnityEditor.PackageManager.PackageInfo package =
                    UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Settings).Assembly);
                // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
                if (package == null)
                {
                    throw new InvalidOperationException(
                        "Unable to locate the installed uGUI package for TMP Essential Resources.");
                }

                string packagePath = Path.Combine(
                    package.resolvedPath,
                    "Package Resources",
                    "TMP Essential Resources.unitypackage");
                // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
                if (!File.Exists(packagePath))
                {
                    throw new FileNotFoundException(
                        "TMP Essential Resources package is missing.",
                        packagePath);
                }

                AssetDatabase.ImportPackage(packagePath, interactive: false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
                distanceField = Shader.Find("TextMeshPro/Mobile/Distance Field");
            }

            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (settings == null || distanceField == null)
            {
                throw new InvalidOperationException(
                    "TMP Essential Resources were imported but settings or the mobile SDF shader is unavailable.");
            }
        }

        // 处理 EnumerateCodePoints 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        private static IEnumerable<uint> EnumerateCodePoints(string text)
        {
            // 逐项处理资源或配置条目，保证生成与验证顺序稳定。
            for (int index = 0; index < text.Length; index += 1)
            {
                char current = text[index];
                // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
                if (char.IsHighSurrogate(current) &&
                    index + 1 < text.Length &&
                    char.IsLowSurrogate(text[index + 1]))
                {
                    yield return (uint)char.ConvertToUtf32(current, text[index + 1]);
                    index += 1;
                    continue;
                }

                // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
                if (!char.IsSurrogate(current))
                {
                    yield return current;
                }
            }
        }

        // 确保存在 EnsureDirectory 对应的编辑器流程，并保持资源写入与校验结果可追踪。
        private static void EnsureDirectory(string assetDirectory)
        {
            // 检查编辑器输入、资源状态或写入边界，避免生成不完整资产。
            if (string.IsNullOrEmpty(assetDirectory) || AssetDatabase.IsValidFolder(assetDirectory))
            {
                return;
            }

            string parent = Path.GetDirectoryName(assetDirectory)?.Replace('\\', '/');
            string name = Path.GetFileName(assetDirectory);
            EnsureDirectory(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
