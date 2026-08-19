using System;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>复用单个线框显示配置驱动的轨迹墙，并兼容既有闭合方墙填充与承伤闪光。</summary>
    [DisallowMultipleComponent]
    public sealed class SquareWallView : MonoBehaviour, IDisposable
    {
        private Vector3[] vertices = Array.Empty<Vector3>();
        private readonly int[] triangles = { 0, 1, 2, 0, 2, 3 };
        private LineRenderer edge;
        private MeshFilter fillFilter;
        private MeshRenderer fillRenderer;
        private Mesh fillMesh;
        private Material edgeMaterial;
        private Material fillMaterial;
        private Color edgeColor;
        private Color hitColor;
        private float hitFlashRemaining;
        private long currentDurability;
        private long maximumDurability;
        private bool visible;
        private bool disposed;

        /// <summary>获取方墙是否拥有可见且有效的当前几何。</summary>
        public bool IsVisible => visible;

        /// <summary>获取最近同步的当前耐久。</summary>
        public long CurrentDurability => currentDurability;

        /// <summary>获取配置映射后的最大耐久。</summary>
        public long MaximumDurability => maximumDurability;

        /// <summary>获取复用的边缘渲染器，供生产视觉验收读取。</summary>
        public LineRenderer EdgeRenderer => edge;

        private void Awake()
        {
            EnsureCreated();
            Hide();
        }

        /// <summary>以活动方墙快照完整覆盖几何、宽度、颜色与耐久显示。</summary>
        public void Show(in PersistentFieldSnapshot snapshot)
        {
            ThrowIfDisposed();
            if (!snapshot.IsActive ||
                snapshot.GestureType != GestureType.Square ||
                !snapshot.SquareWall.IsConfigured ||
                (snapshot.SpatialResult.IsClosedPath
                    ? snapshot.SpatialResult.VertexCount != 4
                    : snapshot.SpatialResult.VertexCount < 2))
            {
                throw new ArgumentException("Square wall presentation requires an active configured Square field.", nameof(snapshot));
            }

            EnsureCreated();
            int pointCount = snapshot.SpatialResult.VertexCount;
            if (vertices.Length != pointCount)
            {
                vertices = new Vector3[pointCount];
            }

            for (int index = 0; index < pointCount; index++)
            {
                Vector2 vertex = snapshot.SpatialResult.GetVertex(index);
                vertices[index] = new Vector3(vertex.x, vertex.y, 0f);
            }

            edge.loop = snapshot.SpatialResult.IsClosedPath;
            edge.positionCount = pointCount;
            edge.SetPositions(vertices);
            edge.startWidth = snapshot.SquareWall.BoundaryThicknessReferencePixels;
            edge.endWidth = snapshot.SquareWall.BoundaryThicknessReferencePixels;
            edgeColor = snapshot.SquareWall.EdgeColor;
            hitColor = snapshot.SquareWall.HitColor;
            edge.startColor = hitFlashRemaining > 0f ? hitColor : edgeColor;
            edge.endColor = edge.startColor;
            fillMesh.Clear(false);
            fillMaterial.color = snapshot.SquareWall.FillColor;
            if (snapshot.SpatialResult.IsClosedPath)
            {
                fillMesh.vertices = vertices;
                fillMesh.triangles = triangles;
                fillMesh.RecalculateBounds();
                fillRenderer.enabled = true;
            }
            else
            {
                // 双指墙的真实形状就是开放轨迹；不再用两指包围盒补矩形填充。
                fillRenderer.enabled = false;
            }

            currentDurability = snapshot.CurrentDurability;
            maximumDurability = snapshot.SquareWall.MaximumDurability;
            edge.enabled = true;
            visible = true;
        }

        /// <summary>以配置时长切换到受击色；只有实际吸收正伤害时调用。</summary>
        public void PlayImpact(float durationSeconds)
        {
            ThrowIfDisposed();
            if (!visible || float.IsNaN(durationSeconds) || float.IsInfinity(durationSeconds) || durationSeconds <= 0f)
            {
                return;
            }

            hitFlashRemaining = durationSeconds;
            edge.startColor = hitColor;
            edge.endColor = hitColor;
        }

        /// <summary>按玩法时间推进闪光；传入0时保持当前表现。</summary>
        public void Advance(float gameplayDeltaSeconds)
        {
            ThrowIfDisposed();
            if (float.IsNaN(gameplayDeltaSeconds) || float.IsInfinity(gameplayDeltaSeconds) || gameplayDeltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(gameplayDeltaSeconds));
            }

            if (!visible || hitFlashRemaining <= 0f || gameplayDeltaSeconds <= 0f)
            {
                return;
            }

            hitFlashRemaining = Mathf.Max(0f, hitFlashRemaining - gameplayDeltaSeconds);
            if (hitFlashRemaining <= 0f)
            {
                edge.startColor = edgeColor;
                edge.endColor = edgeColor;
            }
        }

        /// <summary>关闭全部Renderer并清空几何，避免场域结束后保留幽灵墙。</summary>
        public void Hide()
        {
            if (disposed)
            {
                return;
            }

            EnsureCreated();
            visible = false;
            currentDurability = 0L;
            maximumDurability = 0L;
            hitFlashRemaining = 0f;
            edge.enabled = false;
            edge.positionCount = 0;
            fillRenderer.enabled = false;
            fillMesh.Clear(false);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            Hide();
            DestroyOwned(fillMesh);
            DestroyOwned(fillMaterial);
            DestroyOwned(edgeMaterial);
            fillMesh = null;
            fillMaterial = null;
            edgeMaterial = null;
            disposed = true;
        }

        private void EnsureCreated()
        {
            if (edge != null)
            {
                return;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                throw new InvalidOperationException("Square wall requires the built-in Sprites/Default shader.");
            }

            edgeMaterial = new Material(shader) { name = "Square Wall Edge Material" };
            edge = gameObject.AddComponent<LineRenderer>();
            edge.useWorldSpace = false;
            edge.loop = true;
            edge.alignment = LineAlignment.TransformZ;
            edge.textureMode = LineTextureMode.Stretch;
            edge.numCornerVertices = 2;
            edge.numCapVertices = 2;
            edge.material = edgeMaterial;
            edge.sortingLayerName = "VFX";
            edge.sortingOrder = 24;

            var fillObject = new GameObject("Fill", typeof(MeshFilter), typeof(MeshRenderer));
            fillObject.transform.SetParent(transform, false);
            fillFilter = fillObject.GetComponent<MeshFilter>();
            fillRenderer = fillObject.GetComponent<MeshRenderer>();
            fillMesh = new Mesh { name = "Square Wall Fill Mesh" };
            fillMesh.MarkDynamic();
            fillFilter.sharedMesh = fillMesh;
            fillMaterial = new Material(shader) { name = "Square Wall Fill Material" };
            fillRenderer.sharedMaterial = fillMaterial;
            fillRenderer.sortingLayerName = "VFX";
            fillRenderer.sortingOrder = 23;
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(SquareWallView));
            }
        }

        private static void DestroyOwned(UnityEngine.Object value)
        {
            if (value == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(value);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(value);
            }
        }
    }
}
