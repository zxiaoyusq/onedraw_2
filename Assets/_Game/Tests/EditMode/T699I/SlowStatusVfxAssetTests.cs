using System;
using System.Linq;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor.Art;
using OneStrokeDemon.Editor.AssetRegistry;
using OneStrokeDemon.Presentation;
using UnityEditor;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699I
{
    /// <summary>验证三角减速配置链、透明纹理、Registry和组件型Prefab保持同一稳定键。</summary>
    [Category("T699I")]
    public sealed class SlowStatusVfxAssetTests
    {
        [Test]
        public void TriangleSlowConfigRegistryAndPrefabExposeInkParticleTopology()
        {
            GameplayConfigService config = AssetRegistryEditorValidator.LoadCanonicalConfig();
            BuffConfig buff = config.GetBuff(ConfigIds.Buffs.BuffSlow30);
            Assert.That(buff.VfxKey, Is.EqualTo(ConfigIds.VfxCues.VfxSlow));
            SkillEffectConfig effect = config
                .GetSkillEffects(ConfigIds.EffectGroups.FxTriangleSlow)
                .Single(candidate => string.Equals(
                    candidate.EffectType,
                    "ApplyBuff",
                    StringComparison.Ordinal));
            Assert.That(effect.BuffId, Is.EqualTo(buff.BuffId));
            Assert.That(effect.VfxKey, Is.EqualTo(buff.VfxKey));

            VfxCueConfig cue = config.GetVfxCue(buff.VfxKey);
            Assert.That(cue.LifeSec, Is.EqualTo(0.8f));
            Assert.That(cue.PoolPrewarm, Is.EqualTo(3));
            Assert.That(cue.FollowTarget, Is.True);
            Assert.That(cue.SortingLayer, Is.EqualTo("VFX"));
            AssetManifestConfig manifest = config.GetAsset(cue.AssetKey);
            Assert.That(manifest.AssetType, Is.EqualTo("Prefab"));
            Assert.That(manifest.AddressOrPath, Is.EqualTo(T699ISlowVfxAuthoring.PrefabPath));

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
            SlowStatusVfxView view = prefab.GetComponent<SlowStatusVfxView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.TriangleRenderer, Is.Not.Null);
            Assert.That(view.TriangleRenderer.loop, Is.True);
            Assert.That(view.TriangleRenderer.useWorldSpace, Is.False);
            Assert.That(view.MistRenderer.sprite, Is.Not.Null);
            Assert.That(
                AssetDatabase.GetAssetPath(view.MistRenderer.sprite),
                Is.EqualTo(T699ISlowVfxAuthoring.MistSpritePath));
            Assert.That(
                view.WispParticleSystems.Count,
                Is.EqualTo(SlowStatusVfxView.WispParticleSystemCount));
            Assert.That(
                view.WispParticleSystems.All(system => !system.main.playOnAwake),
                Is.True);
            Assert.That(view.TalismanParticleSystem.main.playOnAwake, Is.False);

            AssertSpriteImporter(T699ISlowVfxAuthoring.WispSpritePath);
            AssertSpriteImporter(T699ISlowVfxAuthoring.MistSpritePath);
            AssertSpriteImporter(T699ISlowVfxAuthoring.TalismanSpritePath);
            AssetRegistryLoadSummary summary = AssetRegistryEditorValidator.ValidateCanonical();
            Assert.That(summary.EntryCount, Is.EqualTo(config.GetAssetManifest().Count));
        }

        private static void AssertSpriteImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
            Assert.That(importer.alphaIsTransparency, Is.True, path);
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(100f), path);
            Assert.That(importer.maxTextureSize, Is.EqualTo(1024), path);
        }
    }
}
