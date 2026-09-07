using System.Collections.Generic;
using OneStrokeDemon.Fields;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>单个动态网格绘制全部墨段。圆润接头、逐段透明度与玩法中心线共用事实，不建逐段GameObject。</summary>
    public sealed class InkTrailView : MonoBehaviour
    {
        private const int CapSides = 8;
        private InkTrailRuntime ink;
        private StrokeTrailStyle style;
        private Mesh mesh;
        private List<Vector3> vertices;
        private List<Color> colors;
        private List<int> triangles;
        private readonly Vector2[] cap = new Vector2[CapSides];
        public int VisibleSegmentCount { get; private set; }

        public void Initialize(InkTrailRuntime runtime, StrokeTrailStyle trailStyle, Material material)
        {
            ink = runtime; style = trailStyle;
            vertices = new List<Vector3>(ink.Settings.Capacity * 66);
            colors = new List<Color>(ink.Settings.Capacity * 66);
            triangles = new List<int>(ink.Settings.Capacity * 162);
            for (int i = 0; i < CapSides; i++)
                cap[i] = new Vector2(Mathf.Cos(i * Mathf.PI * 2 / CapSides), Mathf.Sin(i * Mathf.PI * 2 / CapSides));
            mesh = new Mesh { name = "Pooled Ink Segments" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerID = style.SortingLayerId;
            renderer.sortingOrder = style.SortingOrder;
        }

        /// <summary>只消费有界墨段，不生成材质实例、临时集合或物理碰撞体。</summary>
        public void Synchronize()
        {
            vertices.Clear(); colors.Clear(); triangles.Clear();
            VisibleSegmentCount = ink.Count;
            // 分层绘制避免后一个段的暗边覆盖前一个段的亮芯。
            for (int layer = 0; layer < 3; layer++)
            {
                Color color = layer == 0 ? style.OuterColor : layer == 1 ? style.BodyColor : style.CoreColor;
                float width = layer == 0 ? style.OuterWidthMultiplier : layer == 1 ? style.BodyWidthMultiplier : style.CoreWidthMultiplier;
                float radius = ink.Settings.Radius * width;
                for (int i = 0; i < ink.Count; i++)
                {
                    InkTrailRuntime.Segment segment = ink.GetSegment(i);
                    Color faded = color;
                    faded.a *= ink.GetOpacity(i);
                    Vector2 direction = (segment.End - segment.Start).normalized;
                    Vector2 normal = new Vector2(-direction.y, direction.x) * radius;
                    int first = vertices.Count;
                    Vertex(segment.Start + normal, faded); Vertex(segment.End + normal, faded);
                    Vertex(segment.End - normal, faded); Vertex(segment.Start - normal, faded);
                    Triangle(first, first + 1, first + 2); Triangle(first, first + 2, first + 3);
                    Disc(segment.Start, radius, faded); Disc(segment.End, radius, faded);
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
        }
        private void Vertex(Vector2 position, Color color) { vertices.Add(position); colors.Add(color); }
        private void Triangle(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }
        private void Disc(Vector2 position, float radius, Color color)
        {
            int first = vertices.Count;
            Vertex(position, color);
            for (int i = 0; i < CapSides; i++) Vertex(position + cap[i] * radius, color);
            for (int i = 0; i < CapSides; i++) Triangle(first, first + 1 + i, first + 1 + (i + 1) % CapSides);
        }
        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
