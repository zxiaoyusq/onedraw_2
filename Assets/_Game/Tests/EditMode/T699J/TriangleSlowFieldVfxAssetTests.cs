using System;
using System.Linq;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor.Art;
using OneStrokeDemon.Editor.AssetRegistry;
using OneStrokeDemon.Presentation;
using OneStrokeDemon.Skills;
using UnityEditor;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699J
{
    /// <summary>验证冰墨封阵配置链、Registry和组件型Prefab保持同一稳定键。</summary>
    [Category("T699J")]
    public sealed class TriangleSlowFieldVfxAssetTests
    {
        [Test]
        public void ConfigRegistryAndPrefabExposeEditableSealTopology()
        {
            GameplayConfigService config = AssetRegistryEditorValidator.LoadCanonicalConfig();
            SkillEffectConfig[] effects = config
                .GetSkillEffects(ConfigIds.EffectGroups.FxTriangleSlow)
                .OrderBy(effect => effect.Order)
                .ToArray();
            Assert.That(effects.Length, Is.EqualTo(2));
            Assert.That(effects[0].EffectType, Is.EqualTo(SkillEffectTypes.ApplyBuff));
            Assert.That(effects[0].VfxKey, Is.EqualTo(ConfigIds.VfxCues.VfxSlow));
            Assert.That(effects[1].EffectType, Is.EqualTo(SkillEffectTypes.PlayVfx));
            Assert.That(effects[1].TargetType, Is.EqualTo(SkillTargetTypes.Battle));
            Assert.That(
                effects[1].VfxKey,
                Is.EqualTo(ConfigIds.VfxCues.VfxTriangleSlowField));

            VfxCueConfig cue = config.GetVfxCue(ConfigIds.VfxCues.VfxTriangleSlowField);
            Assert.That(cue.LifeSec, Is.EqualTo(0.8f));
            Assert.That(cue.PoolPrewarm, Is.EqualTo(1));
            Assert.That(cue.FollowTarget, Is.False);
            Assert.That(cue.SortingLayer, Is.EqualTo("VFX"));
            AssetManifestConfig manifest = config.GetAsset(cue.AssetKey);
            Assert.That(manifest.AssetType, Is.EqualTo("Prefab"));
            Assert.That(
                manifest.AddressOrPath,
                Is.EqualTo(T699JTriangleSlowFieldVfxAuthoring.PrefabPath));

            AssetRegistrySO registry = AssetDatabase.LoadAssetAtPath<AssetRegistrySO>(
                AssetRegistryPaths.CanonicalRegistry);
            AssetRegistryEntry entry = registry.Entries.Single(candidate => string.Equals(
                candidate.AssetKey,
                cue.AssetKey,
                StringComparison.Ordinal));
            Assert.That(AssetDatabase.GetAssetPath(entry.Asset), Is.EqualTo(manifest.AddressOrPath));

            var prefab = entry.Asset as GameObject;
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<VfxPoolItem>(), Is.Not.Null);
            TriangleSlowFieldVfxView view = prefab.GetComponent<TriangleSlowFieldVfxView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.OuterTriangleRenderer.loop, Is.True);
            Assert.That(view.OuterTriangleRenderer.useWorldSpace, Is.False);
            Assert.That(view.InnerTriangleRenderer.loop, Is.True);
            Assert.That(view.InnerTriangleRenderer.useWorldSpace, Is.False);
            Assert.That(
                view.CenterMarkRenderers.Count,
                Is.EqualTo(TriangleSlowFieldVfxView.CenterMarkRendererCount));
            Assert.That(
                view.VertexRingRenderers.Count,
                Is.EqualTo(TriangleSlowFieldVfxView.VertexCount));
            Assert.That(
                view.VertexSplashParticleSystems.Count,
                Is.EqualTo(TriangleSlowFieldVfxView.VertexCount));
            Assert.That(
                view.VertexSplashParticleSystems.All(system => !system.main.playOnAwake),
                Is.True);
            Assert.That(view.CenterFleckParticleSystem.main.playOnAwake, Is.False);
            Assert.That(
                prefab.GetComponentsInChildren<Renderer>(true)
                    .All(renderer => renderer.sortingLayerName == "VFX"),
                Is.True);

            AssetRegistryLoadSummary summary = AssetRegistryEditorValidator.ValidateCanonical();
            Assert.That(summary.EntryCount, Is.EqualTo(config.GetAssetManifest().Count));
            Assert.That(summary.EntryCount, Is.EqualTo(80));
            Assert.That(summary.PrefabCount, Is.EqualTo(45));
        }
    }
}
