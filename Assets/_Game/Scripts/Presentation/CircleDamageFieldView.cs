using System;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>复用线框与填充网格显示圆形法阵或多指伤害带，并在每次伤害Tick时闪烁。</summary>
    [DisallowMultipleComponent]
    public sealed class CircleDamageFieldView : MonoBehaviour, IDisposable
    {
        private const int SegmentCount = 64;
        private readonly Vector3[] edgePositions = new Vector3[SegmentCount];
        private readonly Vector3[] fillVertices = new Vector3[SegmentCount + 1];
        private readonly int[] fillTriangles = new int[SegmentCount * 3];
        private readonly Vector3[] bandVertices = new Vector3[4];
        private readonly int[] bandTriangles = { 0, 1, 2, 0, 2, 3 };
        private LineRenderer edge;
        private MeshRenderer fillRenderer;
        private Mesh fillMesh;
        private Material edgeMaterial;
        private Material fillMaterial;
        private Color edgeColor;
        private Color pulseColor;
        private float pulseRemaining;
        private bool visible;
        private bool disposed;

        public bool IsVisible => visible;
        public LineRenderer EdgeRenderer => edge;

        private void Awake()
        {
            EnsureCreated();
            Hide();
        }

        /// <summary>以活动伤害场域快照完整覆盖圆形或四边带几何、线宽与颜色。</summary>
        public void Show(in PersistentFieldSnapshot snapshot)
        {
            ThrowIfDisposed();
            if (!snapshot.IsActive || snapshot.GestureType != GestureType.Circle ||
                !snapshot.CircleDamage.IsConfigured || snapshot.SpatialResult.RadiusReferencePixels <= 0f ||
                (snapshot.SpatialResult.VertexCount != 0 && snapshot.SpatialResult.VertexCount != 4))
            {
                throw new ArgumentException(
                    "Damage field presentation requires an active configured Circle semantic field.",
                    nameof(snapshot));
            }

            EnsureCreated();
            if (snapshot.SpatialResult.VertexCount == 4)
            {
                for (int index = 0; index < 4; index++)
                {
                    Vector2 vertex = snapshot.SpatialResult.GetVertex(index);
                    bandVertices[index] = new Vector3(vertex.x, vertex.y, 0f);
                }

                edge.positionCount = 4;
                edge.SetPositions(bandVertices);
                fillMesh.Clear(false);
                fillMesh.vertices = bandVertices;
                fillMesh.triangles = bandTriangles;
            }
            else
            {
                Vector2 center = snapshot.SpatialResult.CenterReferencePixels;
                float radius = snapshot.SpatialResult.RadiusReferencePixels;
                fillVertices[0] = new Vector3(center.x, center.y, 0f);
                for (int index = 0; index < SegmentCount; index++)
                {
                    float angle = index * Mathf.PI * 2f / SegmentCount;
                    var point = new Vector3(
                        center.x + Mathf.Cos(angle) * radius,
                        center.y + Mathf.Sin(angle) * radius,
                        0f);
                    edgePositions[index] = point;
                    fillVertices[index + 1] = point;
                    int triangle = index * 3;
                    fillTriangles[triangle] = 0;
                    fillTriangles[triangle + 1] = index + 1;
                    fillTriangles[triangle + 2] = (index + 1) % SegmentCount + 1;
                }

                edge.positionCount = SegmentCount;
                edge.SetPositions(edgePositions);
                fillMesh.Clear(false);
                fillMesh.vertices = fillVertices;
                fillMesh.triangles = fillTriangles;
            }

            edge.startWidth = snapshot.CircleDamage.LineWidthReferencePixels;
            edge.endWidth = snapshot.CircleDamage.LineWidthReferencePixels;
            edgeColor = snapshot.CircleDamage.EdgeColor;
            pulseColor = snapshot.CircleDamage.PulseColor;
            SetEdgeColor(pulseRemaining > 0f ? pulseColor : edgeColor);
            fillMesh.RecalculateBounds();
            fillMaterial.color = snapshot.CircleDamage.FillColor;
            edge.enabled = true;
            fillRenderer.enabled = true;
            visible = true;
        }

        /// <summary>在实际生成伤害Tick时按配置时长切换圆环颜色。</summary>
        public void PlayTick(float durationSeconds)
        {
            ThrowIfDisposed();
            if (!visible || durationSeconds <= 0f || float.IsNaN(durationSeconds) ||
                float.IsInfinity(durationSeconds))
            {
                return;
            }

            pulseRemaining = durationSeconds;
            SetEdgeColor(pulseColor);
        }

        /// <summary>按玩法时间推进闪烁；暂停传入0时保持当前反馈。</summary>
        public void Advance(float gameplayDeltaSeconds)
        {
            ThrowIfDisposed();
            if (gameplayDeltaSeconds < 0f || float.IsNaN(gameplayDeltaSeconds) ||
                float.IsInfinity(gameplayDeltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(gameplayDeltaSeconds));
            }

            if (!visible || pulseRemaining <= 0f || gameplayDeltaSeconds <= 0f)
            {
                return;
            }

            pulseRemaining = Mathf.Max(0f, pulseRemaining - gameplayDeltaSeconds);
            if (pulseRemaining <= 0f)
            {
                SetEdgeColor(edgeColor);
            }
        }

        public void Hide()
        {
            if (disposed)
            {
                return;
            }

            EnsureCreated();
            visible = false;
            pulseRemaining = 0f;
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
            disposed = true;
        }

        private void EnsureCreated()
        {
            if (edge != null)
            {
                return;
            }

            Shader shader = Shader.Find("Sprites/Default") ??
                throw new InvalidOperationException(
                    "Circle damage field requires the built-in Sprites/Default shader.");
            edgeMaterial = new Material(shader) { name = "Circle Field Edge Material" };
            edge = gameObject.AddComponent<LineRenderer>();
            edge.useWorldSpace = false;
            edge.loop = true;
            edge.alignment = LineAlignment.TransformZ;
            edge.numCornerVertices = 2;
            edge.material = edgeMaterial;
            edge.sortingLayerName = "VFX";
            edge.sortingOrder = 22;

            var fillObject = new GameObject("Fill", typeof(MeshFilter), typeof(MeshRenderer));
            fillObject.transform.SetParent(transform, false);
            var filter = fillObject.GetComponent<MeshFilter>();
            fillRenderer = fillObject.GetComponent<MeshRenderer>();
            fillMesh = new Mesh { name = "Circle Field Fill Mesh" };
            fillMesh.MarkDynamic();
            filter.sharedMesh = fillMesh;
            fillMaterial = new Material(shader) { name = "Circle Field Fill Material" };
            fillRenderer.sharedMaterial = fillMaterial;
            fillRenderer.sortingLayerName = "VFX";
            fillRenderer.sortingOrder = 21;
        }

        private void SetEdgeColor(Color color)
        {
            edge.startColor = color;
            edge.endColor = color;
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(CircleDamageFieldView));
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
