using System;
using System.Linq;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Editor.Art;
using OneStrokeDemon.Editor.AssetRegistry;
using OneStrokeDemon.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using UnityObject = UnityEngine.Object;

namespace OneStrokeDemon.Tests.EditMode.T699K
{
    /// <summary>验证背景固定/滚动两种模式、配置资源链和循环拼接合同。</summary>
    [Category("T699K")]
    public sealed class BattleBackgroundViewTests
    {
        [Test]
        public void FixedModeKeepsOneTileAndOriginalXyStretch()
        {
            Sprite sprite = CreateSprite(200, 100);
            var root = new GameObject("Fixed Background Test", typeof(BattleBackgroundView));
            try
            {
                BattleBackgroundView view = root.GetComponent<BattleBackgroundView>();
                view.Configure(sprite, false, 24f, 1920f, 1080f);

                Assert.That(view.IsScrolling, Is.False);
                Assert.That(view.TileCount, Is.EqualTo(1));
                SpriteRenderer tile = view.GetTile(0);
                Assert.That(tile.transform.localPosition, Is.EqualTo(new Vector3(960f, 540f, 0f)));
                Assert.That(tile.transform.localScale.x, Is.EqualTo(960f).Within(0.001f));
                Assert.That(tile.transform.localScale.y, Is.EqualTo(1080f).Within(0.001f));
                Vector3 before = tile.transform.localPosition;
                view.Advance(10f);
                Assert.That(tile.transform.localPosition, Is.EqualTo(before));
            }
            finally
            {
                UnityObject.DestroyImmediate(root);
                UnityObject.DestroyImmediate(sprite.texture);
                UnityObject.DestroyImmediate(sprite);
            }
        }

        [Test]
        public void ScrollingModeUsesThreeUniformMirroredTilesAndWrapsWithoutGap()
        {
            Sprite sprite = CreateSprite(400, 200);
            var root = new GameObject("Scrolling Background Test", typeof(BattleBackgroundView));
            try
            {
                BattleBackgroundView view = root.GetComponent<BattleBackgroundView>();
                view.Configure(sprite, true, 24f, 1920f, 1080f);

                Assert.That(view.IsScrolling, Is.True);
                Assert.That(view.TileCount, Is.EqualTo(3));
                Assert.That(view.TileWidthRefPx, Is.EqualTo(2160f).Within(0.001f));
                Assert.That(view.GetTile(0).flipX, Is.True);
                Assert.That(view.GetTile(1).flipX, Is.False);
                Assert.That(view.GetTile(2).flipX, Is.True);
                Assert.That(
                    view.GetTile(1).transform.localScale.x,
                    Is.EqualTo(view.GetTile(1).transform.localScale.y).Within(0.001f));

                float before = view.GetTile(1).transform.localPosition.x;
                view.Advance(1f);
                Assert.That(view.GetTile(1).transform.localPosition.x, Is.EqualTo(before - 24f));
                view.Advance(250f);

                SpriteRenderer[] ordered = Enumerable.Range(0, view.TileCount)
                    .Select(view.GetTile)
                    .OrderBy(tile => tile.transform.localPosition.x)
                    .ToArray();
                for (int index = 1; index < ordered.Length; index += 1)
                {
                    Assert.That(
                        ordered[index].transform.localPosition.x -
                        ordered[index - 1].transform.localPosition.x,
                        Is.EqualTo(view.TileWidthRefPx).Within(0.001f));
                    Assert.That(ordered[index].flipX, Is.Not.EqualTo(ordered[index - 1].flipX));
                }

                Assert.That(
                    ordered[0].transform.localPosition.x + (view.TileWidthRefPx * 0.5f),
                    Is.GreaterThan(0f));
                Assert.That(
                    ordered[^1].transform.localPosition.x - (view.TileWidthRefPx * 0.5f),
                    Is.GreaterThanOrEqualTo(1920f));
            }
            finally
            {
                UnityObject.DestroyImmediate(root);
                UnityObject.DestroyImmediate(sprite.texture);
                UnityObject.DestroyImmediate(sprite);
            }
        }

        [Test]
        public void ConfigAtlasAndRegistryBindSelectedScrollingBackground()
        {
            GameplayConfigService config = AssetRegistryEditorValidator.LoadCanonicalConfig();
            Assert.That(config.ContentVersion, Is.EqualTo("0.22.0-sample"));
            Assert.That(
                config.GetGlobal(ConfigIds.GlobalKeys.BattleBackgroundScrollEnabled).BoolValue,
                Is.True);
            Assert.That(
                config.GetGlobal(ConfigIds.GlobalKeys.BattleBackgroundScrollSpeedRefPxPerSec).FloatValue,
                Is.EqualTo(56f));
            Assert.That(
                config.GetLevels().All(level => level.BackgroundAssetKey == T699KBattleBackgroundAuthoring.AssetKey),
                Is.True);

            AssetManifestConfig manifest = config.GetAsset(T699KBattleBackgroundAuthoring.AssetKey);
            Assert.That(manifest.AssetType, Is.EqualTo("Sprite"));
            Assert.That(manifest.AddressOrPath, Is.EqualTo(T699KBattleBackgroundAuthoring.TexturePath));
            var importer = AssetImporter.GetAtPath(manifest.AddressOrPath) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(100f));
            Assert.That(importer.maxTextureSize, Is.EqualTo(4096));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(manifest.AddressOrPath);
            Assert.That(sprite, Is.Not.Null);
            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(T630ArtAssetPaths.BackgroundAtlas);
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.CanBindTo(sprite), Is.True);

            AssetRegistrySO registry = AssetDatabase.LoadAssetAtPath<AssetRegistrySO>(
                AssetRegistryPaths.CanonicalRegistry);
            AssetRegistryEntry entry = registry.Entries.Single(candidate => string.Equals(
                candidate.AssetKey,
                manifest.AssetKey,
                StringComparison.Ordinal));
            Assert.That(entry.Asset, Is.SameAs(sprite));
            AssetRegistryLoadSummary summary = AssetRegistryEditorValidator.ValidateCanonical();
            Assert.That(summary.EntryCount, Is.EqualTo(76));
            Assert.That(summary.PrefabCount, Is.EqualTo(43));
            Assert.That(summary.SpriteCount, Is.EqualTo(17));
        }

        private static Sprite CreateSprite(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f);
        }
    }
}
