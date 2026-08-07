using System;
using System.Linq;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor.AssetRegistry;
using OneStrokeDemon.Presentation;
using UnityEditor;
using UnityEngine;

namespace OneStrokeDemon.Editor.Art
{
    /// <summary>通过Unity序列化API创建D方案水墨寒雾减速Prefab，并绑定现有vfx_slow稳定键。</summary>
    public static class T699ISlowVfxAuthoring
    {
        public const string AssetKey = "vfx_slow";
        public const string PrefabPath = "Assets/_Game/Art/VFX/vfx_slow.prefab";
        public const string MenuPath = "One Stroke Demon/T699I/Create Ink Slow VFX Prefab";
        public const string WispSpritePath =
            "Assets/_Game/Art/VFX/Sprites/Slow/slow_ink_wisp.png";
        public const string MistSpritePath =
            "Assets/_Game/Art/VFX/Sprites/Slow/slow_ink_mist.png";
        public const string TalismanSpritePath =
            "Assets/_Game/Art/VFX/Sprites/Slow/slow_talisman.png";

        private const string MaterialFolder = "Assets/_Game/Art/VFX/Materials/Slow";
        private const string WispMaterialPath = MaterialFolder + "/slow_ink_wisp.mat";
        private const string TalismanMaterialPath = MaterialFolder + "/slow_talisman.mat";
        private const string LineMaterialPath = MaterialFolder + "/slow_triangle_line.mat";
        private const float SourceDesignToUnityUnit = 0.04f;
        private static readonly Color Cyan = new Color32(176, 247, 255, 238);

        /// <summary>幂等导入三张透明纹理，重建三角、寒雾、灵焰和符纸粒子拓扑。</summary>
        [MenuItem(MenuPath)]
        public static void CreateOrRepairPrefab()
        {
            ConfigureTexture(WispSpritePath);
            ConfigureTexture(MistSpritePath);
            ConfigureTexture(TalismanSpritePath);
            Sprite wispSprite = LoadRequiredSprite(WispSpritePath);
            Sprite mistSprite = LoadRequiredSprite(MistSpritePath);
            Sprite talismanSprite = LoadRequiredSprite(TalismanSpritePath);
            EnsureAssetFolder(MaterialFolder);
            Material wispMaterial = CreateOrUpdateParticleMaterial(
                WispMaterialPath,
                wispSprite.texture);
            Material talismanMaterial = CreateOrUpdateParticleMaterial(
                TalismanMaterialPath,
                talismanSprite.texture);
            Material lineMaterial = CreateOrUpdateLineMaterial(LineMaterialPath);

            GameObject root = null;
            try
            {
                root = new GameObject(AssetKey);
                root.AddComponent<VfxPoolItem>();
                var view = root.AddComponent<SlowStatusVfxView>();

                var triangleRoot = new GameObject("Ink Triangle");
                triangleRoot.transform.SetParent(root.transform, false);
                LineRenderer triangle = CreateTriangle(
                    triangleRoot.transform,
                    lineMaterial);

                SpriteRenderer mist = CreateMist(root.transform, mistSprite);
                Vector3[] corners =
                {
                    new Vector3(0f, 64f * SourceDesignToUnityUnit, 0f),
                    new Vector3(56f * SourceDesignToUnityUnit, -32f * SourceDesignToUnityUnit, 0f),
                    new Vector3(-56f * SourceDesignToUnityUnit, -32f * SourceDesignToUnityUnit, 0f),
                };
                var wisps = new ParticleSystem[SlowStatusVfxView.WispParticleSystemCount];
                for (int index = 0; index < wisps.Length; index++)
                {
                    wisps[index] = CreateWispSystem(
                        root.transform,
                        $"Corner Wisp {index + 1:00}",
                        corners[index],
                        wispMaterial,
                        index);
                }

                ParticleSystem talismans = CreateTalismanSystem(
                    root.transform,
                    talismanMaterial);
                view.ConfigureForAuthoring(
                    triangleRoot.transform,
                    triangle,
                    mist,
                    wisps,
                    talismans);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                    root,
                    PrefabPath,
                    out bool success);
                if (!success || prefab == null)
                {
                    throw new InvalidOperationException(
                        $"Unity failed to save slow VFX prefab at '{PrefabPath}'.");
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                BindRegistry(prefab);
                Selection.activeObject = prefab;
                Debug.Log(
                    $"T699I_SLOW_VFX_PREFAB_PASS path={PrefabPath} " +
                    $"wisps={wisps.Length} talismans=1 triangle=1 mist=1");
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static void ConfigureTexture(string path)
        {
            AssetDatabase.ImportAsset(
                path,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing TextureImporter for '{path}'.");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.compressionQuality = 100;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }

        private static LineRenderer CreateTriangle(Transform parent, Material material)
        {
            var child = new GameObject("Triangle Brush Stroke");
            child.transform.SetParent(parent, false);
            LineRenderer renderer = child.AddComponent<LineRenderer>();
            renderer.sharedMaterial = material;
            renderer.useWorldSpace = false;
            renderer.loop = true;
            renderer.positionCount = 3;
            renderer.SetPositions(new[]
            {
                new Vector3(0f, 64f * SourceDesignToUnityUnit, 0f),
                new Vector3(56f * SourceDesignToUnityUnit, -32f * SourceDesignToUnityUnit, 0f),
                new Vector3(-56f * SourceDesignToUnityUnit, -32f * SourceDesignToUnityUnit, 0f),
            });
            renderer.startWidth = 4f * SourceDesignToUnityUnit;
            renderer.endWidth = 4f * SourceDesignToUnityUnit;
            renderer.startColor = Cyan;
            renderer.endColor = Cyan;
            renderer.numCapVertices = 3;
            renderer.numCornerVertices = 3;
            renderer.textureMode = LineTextureMode.Stretch;
            renderer.alignment = LineAlignment.View;
            renderer.sortingLayerName = "VFX";
            renderer.sortingOrder = 30;
            return renderer;
        }

        private static SpriteRenderer CreateMist(Transform parent, Sprite sprite)
        {
            var child = new GameObject("Ground Ink Mist");
            child.transform.SetParent(parent, false);
            child.transform.localPosition = new Vector3(
                0f,
                -34f * SourceDesignToUnityUnit,
                0f);
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.72f, 0.97f, 1f, 0.78f);
            renderer.sortingLayerName = "VFX";
            renderer.sortingOrder = 31;
            return renderer;
        }

        private static ParticleSystem CreateWispSystem(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material material,
            int index)
        {
            ParticleSystem system = CreateParticleSystem(parent, name, 4);
            system.transform.localPosition = localPosition;
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.62f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(
                30f * SourceDesignToUnityUnit,
                38f * SourceDesignToUnityUnit);
            main.startSpeed = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(
                (-12f + index * 8f) * Mathf.Deg2Rad,
                (12f + index * 8f) * Mathf.Deg2Rad);
            main.startColor = new Color(0.76f, 0.97f, 1f, 0.92f);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            ConfigureFade(system, 0.2f, 1f, 0f);
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "VFX";
            renderer.sortingOrder = 32;
            return system;
        }

        private static ParticleSystem CreateTalismanSystem(
            Transform parent,
            Material material)
        {
            ParticleSystem system = CreateParticleSystem(parent, "Falling Talisman Flecks", 24);
            system.transform.localPosition = new Vector3(
                0f,
                8f * SourceDesignToUnityUnit,
                0f);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(
                13f * SourceDesignToUnityUnit,
                21f * SourceDesignToUnityUnit);
            main.startSpeed = new ParticleSystem.MinMaxCurve(
                8f * SourceDesignToUnityUnit,
                18f * SourceDesignToUnityUnit);
            main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            main.startColor = new Color(1f, 1f, 1f, 0.88f);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.08f, 7) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 46f * SourceDesignToUnityUnit;
            shape.radiusThickness = 1f;

            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.y = -18f * SourceDesignToUnityUnit;
            ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            ConfigureFade(system, 0f, 1f, 0f);
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "VFX";
            renderer.sortingOrder = 33;
            return system;
        }

        private static ParticleSystem CreateParticleSystem(
            Transform parent,
            string name,
            int maximumParticleCount)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            ParticleSystem system = child.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = maximumParticleCount;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystemRenderer renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        private static void ConfigureFade(
            ParticleSystem system,
            float startAlpha,
            float middleAlpha,
            float endAlpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(startAlpha, 0f),
                    new GradientAlphaKey(middleAlpha, 0.18f),
                    new GradientAlphaKey(endAlpha, 1f),
                });
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(
                1f,
                AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.05f));
        }

        private static Material CreateOrUpdateParticleMaterial(
            string path,
            Texture texture)
        {
            Material template = AssetDatabase.GetBuiltinExtraResource<Material>(
                "Default-ParticleSystem.mat");
            if (template == null)
            {
                throw new InvalidOperationException("Default particle material is unavailable.");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(template);
                AssetDatabase.CreateAsset(material, path);
            }

            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateOrUpdateLineMaterial(string path)
        {
            // LineRenderer固定使用兼容其网格布局的透明Sprite Shader，避免依赖管线专用材质。
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                throw new InvalidOperationException(
                    "The line-compatible transparent sprite shader is unavailable.");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.color = Color.white;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Sprite LoadRequiredSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().SingleOrDefault();
            if (sprite == null)
            {
                throw new InvalidOperationException($"Missing single Sprite at '{path}'.");
            }

            return sprite;
        }

        private static void EnsureAssetFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int index = 1; index < parts.Length; index++)
            {
                string next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }

        private static void BindRegistry(GameObject prefab)
        {
            GameplayConfigService config = AssetRegistryEditorValidator.LoadCanonicalConfig();
            AssetManifestConfig expected = config.GetAsset(AssetKey);
            if (!string.Equals(expected.AssetType, "Prefab", StringComparison.Ordinal) ||
                !string.Equals(expected.AddressOrPath, PrefabPath, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"{AssetKey} must be configured as Prefab at '{PrefabPath}'.");
            }

            AssetRegistryAuthoring.CreateOrRepairCanonicalRegistry();
            AssetRegistrySO registry = AssetDatabase.LoadAssetAtPath<AssetRegistrySO>(
                AssetRegistryPaths.CanonicalRegistry);
            if (registry == null)
            {
                throw new InvalidOperationException("Canonical AssetRegistry is missing.");
            }

            AssetRegistryEntry[] entries = registry.Entries
                .Select(entry => string.Equals(entry.AssetKey, AssetKey, StringComparison.Ordinal)
                    ? new AssetRegistryEntry(entry.AssetKey, prefab)
                    : new AssetRegistryEntry(entry.AssetKey, entry.Asset))
                .ToArray();
            if (entries.Count(entry =>
                    string.Equals(entry.AssetKey, AssetKey, StringComparison.Ordinal)) != 1)
            {
                throw new InvalidOperationException(
                    $"AssetRegistry must contain exactly one '{AssetKey}' entry.");
            }

            registry.ReplaceEntriesForEditor(entries);
            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            AssetRegistryEditorValidator.ValidateCanonical();
        }
    }
}
