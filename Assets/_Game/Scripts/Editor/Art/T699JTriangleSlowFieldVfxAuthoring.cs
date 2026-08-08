using System;
using System.Linq;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor.AssetRegistry;
using OneStrokeDemon.Presentation;
using UnityEditor;
using UnityEngine;

namespace OneStrokeDemon.Editor.Art
{
    /// <summary>通过Unity序列化API创建C方案冰墨封阵Prefab并绑定独立区域VFX稳定键。</summary>
    public static class T699JTriangleSlowFieldVfxAuthoring
    {
        public const string AssetKey = "vfx_triangle_slow_field";
        public const string PrefabPath = "Assets/_Game/Art/VFX/vfx_triangle_slow_field.prefab";
        public const string MenuPath =
            "One Stroke Demon/T699J/Create Triangle Slow Field VFX Prefab";

        private const string LineMaterialPath =
            "Assets/_Game/Art/VFX/Materials/Slow/slow_triangle_line.mat";
        private const string WispMaterialPath =
            "Assets/_Game/Art/VFX/Materials/Slow/slow_ink_wisp.mat";
        private const string TalismanMaterialPath =
            "Assets/_Game/Art/VFX/Materials/Slow/slow_talisman.mat";
        private static readonly Color OuterCyan = new Color32(174, 245, 255, 230);
        private static readonly Color InnerCyan = new Color32(160, 236, 255, 155);
        private static readonly Color SealWhite = new Color32(224, 253, 255, 225);

        /// <summary>幂等重建外/内三角、中心抽象冰墨印、三处顶点墨印和粒子层。</summary>
        [MenuItem(MenuPath)]
        public static void CreateOrRepairPrefab()
        {
            Material lineMaterial = LoadRequiredMaterial(LineMaterialPath);
            Material wispMaterial = LoadRequiredMaterial(WispMaterialPath);
            Material talismanMaterial = LoadRequiredMaterial(TalismanMaterialPath);
            GameObject root = null;
            try
            {
                root = new GameObject(AssetKey);
                root.AddComponent<VfxPoolItem>();
                var view = root.AddComponent<TriangleSlowFieldVfxView>();

                LineRenderer outer = CreateTriangleLine(
                    root.transform,
                    "Outer Ink Triangle",
                    lineMaterial,
                    OuterCyan,
                    7f,
                    22,
                    1f);
                LineRenderer inner = CreateTriangleLine(
                    root.transform,
                    "Inner Echo Triangle",
                    lineMaterial,
                    InnerCyan,
                    3.5f,
                    23,
                    0.7f);

                var centerRoot = new GameObject("Abstract Frost Ink Seal").transform;
                centerRoot.SetParent(root.transform, false);
                var centerMarks = new LineRenderer[TriangleSlowFieldVfxView.CenterMarkRendererCount];
                centerMarks[0] = CreateCircleLine(
                    centerRoot,
                    "Center Broken Ring",
                    lineMaterial,
                    SealWhite,
                    3f,
                    24,
                    20,
                    30f);
                for (int index = 1; index < centerMarks.Length; index++)
                {
                    centerMarks[index] = CreateSegmentLine(
                        centerRoot,
                        $"Center Frost Stroke {index:00}",
                        lineMaterial,
                        SealWhite,
                        3f,
                        24,
                        (index - 1) * 60f,
                        52f);
                }

                var vertexRings = new LineRenderer[TriangleSlowFieldVfxView.VertexCount];
                var vertexSplashes = new ParticleSystem[TriangleSlowFieldVfxView.VertexCount];
                Vector3[] placeholderVertices =
                {
                    new Vector3(0f, 240f, 0f),
                    new Vector3(260f, -180f, 0f),
                    new Vector3(-260f, -180f, 0f),
                };
                for (int index = 0; index < TriangleSlowFieldVfxView.VertexCount; index++)
                {
                    vertexRings[index] = CreateCircleLine(
                        root.transform,
                        $"Vertex Ink Ring {index + 1:00}",
                        lineMaterial,
                        OuterCyan,
                        4.5f,
                        24,
                        18,
                        15f);
                    vertexRings[index].transform.localPosition = placeholderVertices[index];
                    vertexSplashes[index] = CreateVertexSplash(
                        root.transform,
                        $"Vertex Ink Splash {index + 1:00}",
                        placeholderVertices[index],
                        wispMaterial,
                        index);
                }

                ParticleSystem centerFlecks = CreateCenterFlecks(
                    root.transform,
                    talismanMaterial);
                view.ConfigureForAuthoring(
                    outer,
                    inner,
                    centerRoot,
                    centerMarks,
                    vertexRings,
                    vertexSplashes,
                    centerFlecks);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                    root,
                    PrefabPath,
                    out bool success);
                if (!success || prefab == null)
                {
                    throw new InvalidOperationException(
                        $"Unity failed to save triangle slow field VFX at '{PrefabPath}'.");
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                BindRegistry(prefab);
                Selection.activeObject = prefab;
                Debug.Log(
                    $"T699J_TRIANGLE_FIELD_VFX_PREFAB_PASS path={PrefabPath} " +
                    $"outer=1 inner=1 center={centerMarks.Length} " +
                    $"vertices={vertexRings.Length} particles={vertexSplashes.Length + 1}");
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static LineRenderer CreateTriangleLine(
            Transform parent,
            string name,
            Material material,
            Color color,
            float width,
            int sortingOrder,
            float scale)
        {
            LineRenderer renderer = CreateLine(
                parent,
                name,
                material,
                color,
                width,
                sortingOrder,
                loop: true,
                positionCount: 3);
            renderer.SetPositions(new[]
            {
                new Vector3(0f, 240f, 0f) * scale,
                new Vector3(260f, -180f, 0f) * scale,
                new Vector3(-260f, -180f, 0f) * scale,
            });
            return renderer;
        }

        private static LineRenderer CreateCircleLine(
            Transform parent,
            string name,
            Material material,
            Color color,
            float width,
            int sortingOrder,
            int pointCount,
            float radius)
        {
            LineRenderer renderer = CreateLine(
                parent,
                name,
                material,
                color,
                width,
                sortingOrder,
                loop: true,
                positionCount: pointCount);
            for (int index = 0; index < pointCount; index++)
            {
                float angle = Mathf.PI * 2f * index / pointCount;
                renderer.SetPosition(index, new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius,
                    0f));
            }

            return renderer;
        }

        private static LineRenderer CreateSegmentLine(
            Transform parent,
            string name,
            Material material,
            Color color,
            float width,
            int sortingOrder,
            float angleDegrees,
            float radius)
        {
            LineRenderer renderer = CreateLine(
                parent,
                name,
                material,
                color,
                width,
                sortingOrder,
                loop: false,
                positionCount: 2);
            float angle = angleDegrees * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            renderer.SetPosition(0, -direction * radius);
            renderer.SetPosition(1, direction * radius);
            return renderer;
        }

        private static LineRenderer CreateLine(
            Transform parent,
            string name,
            Material material,
            Color color,
            float width,
            int sortingOrder,
            bool loop,
            int positionCount)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            LineRenderer renderer = child.AddComponent<LineRenderer>();
            renderer.sharedMaterial = material;
            renderer.useWorldSpace = false;
            renderer.loop = loop;
            renderer.positionCount = positionCount;
            renderer.startWidth = width;
            renderer.endWidth = width;
            renderer.startColor = color;
            renderer.endColor = color;
            renderer.numCapVertices = 3;
            renderer.numCornerVertices = 3;
            renderer.textureMode = LineTextureMode.Stretch;
            renderer.alignment = LineAlignment.View;
            renderer.sortingLayerName = "VFX";
            renderer.sortingOrder = sortingOrder;
            renderer.enabled = false;
            return renderer;
        }

        private static ParticleSystem CreateVertexSplash(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material material,
            int index)
        {
            ParticleSystem system = CreateParticleSystem(parent, name, 18);
            system.transform.localPosition = localPosition;
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.72f);
            main.startSize = new ParticleSystem.MinMaxCurve(24f, 46f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 24f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            main.startColor = new Color(0.72f, 0.96f, 1f, 0.82f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.02f * index, 5) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 12f;
            shape.radiusThickness = 1f;
            ConfigureFade(system, 0.1f, 0.9f, 0f);
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "VFX";
            renderer.sortingOrder = 26;
            return system;
        }

        private static ParticleSystem CreateCenterFlecks(Transform parent, Material material)
        {
            ParticleSystem system = CreateParticleSystem(parent, "Center Talisman Flecks", 24);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.78f);
            main.startSize = new ParticleSystem.MinMaxCurve(11f, 20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 45f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            main.startColor = new Color(0.9f, 1f, 1f, 0.78f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.06f, 8) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 36f;
            shape.radiusThickness = 1f;
            ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
            ConfigureFade(system, 0f, 0.9f, 0f);
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "VFX";
            renderer.sortingOrder = 26;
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
                    new GradientAlphaKey(middleAlpha, 0.16f),
                    new GradientAlphaKey(endAlpha, 1f),
                });
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(
                1f,
                AnimationCurve.EaseInOut(0f, 0.65f, 1f, 1.08f));
        }

        private static Material LoadRequiredMaterial(string path)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new InvalidOperationException($"Required VFX material is missing at '{path}'.");
            }

            return material;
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
