using System;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>按参考像素空间显示固定背景，或以镜像相邻图块执行无缝横向循环。</summary>
    [DisallowMultipleComponent]
    public sealed class BattleBackgroundView : MonoBehaviour
    {
        private const int ScrollingTileCount = 3;
        private const int BackgroundSortingOrder = -100;

        private SpriteRenderer[] tiles = Array.Empty<SpriteRenderer>();
        private float tileWidth;

        public bool IsScrolling { get; private set; }

        public float ScrollSpeedRefPxPerSec { get; private set; }

        public int TileCount => tiles.Length;

        public float TileWidthRefPx => tileWidth;

        /// <summary>用配置与Registry解析后的资源初始化背景；固定模式保持原有XY拉伸语义。</summary>
        public void Configure(
            Sprite sprite,
            bool scrolling,
            float scrollSpeedRefPxPerSec,
            float referenceWidth,
            float referenceHeight)
        {
            if (sprite == null)
            {
                throw new ArgumentNullException(nameof(sprite));
            }

            if (!IsFinitePositive(referenceWidth) || !IsFinitePositive(referenceHeight))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(referenceWidth),
                    "Reference dimensions must be finite positive values.");
            }

            if (!IsFinite(scrollSpeedRefPxPerSec) || scrollSpeedRefPxPerSec < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(scrollSpeedRefPxPerSec),
                    "Background scroll speed must be finite and non-negative.");
            }

            if (tiles.Length != 0)
            {
                throw new InvalidOperationException("Battle background can only be configured once.");
            }

            if (!IsFinitePositive(sprite.bounds.size.x) || !IsFinitePositive(sprite.bounds.size.y))
            {
                throw new ArgumentException("Background Sprite bounds must be finite and non-empty.", nameof(sprite));
            }

            IsScrolling = scrolling;
            ScrollSpeedRefPxPerSec = scrollSpeedRefPxPerSec;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            if (!scrolling)
            {
                ConfigureFixed(sprite, referenceWidth, referenceHeight);
                return;
            }

            ConfigureScrolling(sprite, referenceWidth, referenceHeight);
        }

        /// <summary>按Gameplay时间推进滚动；暂停、结算或全局时间缩放均由调用方的delta统一决定。</summary>
        public void Advance(float gameplayDeltaSeconds)
        {
            if (!IsFinite(gameplayDeltaSeconds) || gameplayDeltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(gameplayDeltaSeconds),
                    "Gameplay delta must be finite and non-negative.");
            }

            if (!IsScrolling || gameplayDeltaSeconds == 0f || ScrollSpeedRefPxPerSec == 0f)
            {
                return;
            }

            float distance = ScrollSpeedRefPxPerSec * gameplayDeltaSeconds;
            for (int index = 0; index < tiles.Length; index += 1)
            {
                Transform tile = tiles[index].transform;
                Vector3 position = tile.localPosition;
                position.x -= distance;
                tile.localPosition = position;
            }

            // 每次只回收已经完整离开左边界的最左图块，并延续镜像奇偶关系。
            while (TryFindOffscreenLeft(out SpriteRenderer leftmost, out SpriteRenderer rightmost))
            {
                Vector3 position = leftmost.transform.localPosition;
                position.x = rightmost.transform.localPosition.x + tileWidth;
                leftmost.transform.localPosition = position;
                leftmost.flipX = !rightmost.flipX;
            }
        }

        public SpriteRenderer GetTile(int index) => tiles[index];

        private void ConfigureFixed(Sprite sprite, float referenceWidth, float referenceHeight)
        {
            SpriteRenderer renderer = CreateTile(sprite, "Fixed Tile", false);
            renderer.transform.localPosition = new Vector3(
                referenceWidth * 0.5f,
                referenceHeight * 0.5f,
                0f);
            renderer.transform.localScale = new Vector3(
                referenceWidth / sprite.bounds.size.x,
                referenceHeight / sprite.bounds.size.y,
                1f);
            tiles = new[] { renderer };
            tileWidth = referenceWidth;
        }

        private void ConfigureScrolling(Sprite sprite, float referenceWidth, float referenceHeight)
        {
            float uniformScale = referenceHeight / sprite.bounds.size.y;
            tileWidth = sprite.bounds.size.x * uniformScale;
            if (tileWidth < referenceWidth)
            {
                throw new ArgumentException(
                    "Scrolling background Sprite must cover the reference width when fitted to height.",
                    nameof(sprite));
            }

            tiles = new SpriteRenderer[ScrollingTileCount];
            float centerX = referenceWidth * 0.5f;
            float centerY = referenceHeight * 0.5f;
            for (int index = 0; index < tiles.Length; index += 1)
            {
                bool flipX = index % 2 == 0;
                SpriteRenderer renderer = CreateTile(sprite, $"Scrolling Tile {index + 1}", flipX);
                renderer.transform.localPosition = new Vector3(
                    centerX + ((index - 1) * tileWidth),
                    centerY,
                    0f);
                renderer.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
                tiles[index] = renderer;
            }
        }

        private SpriteRenderer CreateTile(Sprite sprite, string tileName, bool flipX)
        {
            var tile = new GameObject(tileName, typeof(SpriteRenderer));
            tile.transform.SetParent(transform, false);
            SpriteRenderer renderer = tile.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.flipX = flipX;
            renderer.sortingLayerName = "Background";
            renderer.sortingOrder = BackgroundSortingOrder;
            return renderer;
        }

        private bool TryFindOffscreenLeft(
            out SpriteRenderer offscreenLeft,
            out SpriteRenderer rightmost)
        {
            offscreenLeft = tiles[0];
            rightmost = tiles[0];
            for (int index = 1; index < tiles.Length; index += 1)
            {
                if (tiles[index].transform.localPosition.x < offscreenLeft.transform.localPosition.x)
                {
                    offscreenLeft = tiles[index];
                }

                if (tiles[index].transform.localPosition.x > rightmost.transform.localPosition.x)
                {
                    rightmost = tiles[index];
                }
            }

            return offscreenLeft.transform.localPosition.x + (tileWidth * 0.5f) <= 0f;
        }

        private static bool IsFinitePositive(float value) => IsFinite(value) && value > 0f;

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
