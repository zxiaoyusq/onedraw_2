using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.EditMode.T699U
{
    /// <summary>验证教程形状示意生成闭合且可辨认的三角、方块和圆形网格。</summary>
    [Category("T699U")]
    public sealed class TutorialShapeGuideTests
    {
        [TestCase(TutorialGestureType.Triangle, 20)]
        [TestCase(TutorialGestureType.Square, 24)]
        [TestCase(TutorialGestureType.Circle, 104)]
        [TestCase(TutorialGestureType.TwoFingerDown, 52)]
        [TestCase(TutorialGestureType.TwoFingerPinchIn, 52)]
        [TestCase(TutorialGestureType.TwoFingerUp, 52)]
        public void SpecialShapeGuideUsesDedicatedClosedPath(
            TutorialGestureType gestureType,
            int expectedVertexCount)
        {
            Mesh mesh = BuildMesh(gestureType);
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(expectedVertexCount));
                Assert.That(mesh.bounds.size.x, Is.GreaterThan(
                    gestureType == TutorialGestureType.TwoFingerDown || gestureType == TutorialGestureType.TwoFingerUp ? 120f : 200f));
                Assert.That(mesh.bounds.size.y, Is.GreaterThan(
                    gestureType == TutorialGestureType.TwoFingerPinchIn ? 20f : 200f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void HiddenGuideProducesNoGeometry()
        {
            Mesh mesh = BuildMesh(TutorialGestureType.None);
            try
            {
                Assert.That(mesh.vertexCount, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        private static Mesh BuildMesh(TutorialGestureType gestureType)
        {
            var owner = new GameObject(
                "T699U Tutorial Shape Guide",
                typeof(RectTransform),
                typeof(TutorialGestureGraphic));
            try
            {
                var rect = owner.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(400f, 400f);
                TutorialGestureGraphic graphic = owner.GetComponent<TutorialGestureGraphic>();
                graphic.color = Color.cyan;
                graphic.SetGesture(gestureType);

                MethodInfo populate = typeof(TutorialGestureGraphic).GetMethod(
                    "OnPopulateMesh",
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    binder: null,
                    types: new[] { typeof(VertexHelper) },
                    modifiers: null);
                Assert.That(populate, Is.Not.Null);
                using var helper = new VertexHelper();
                populate.Invoke(graphic, new object[] { helper });
                var mesh = new Mesh { name = $"T699U {gestureType} Mesh" };
                helper.FillMesh(mesh);
                return mesh;
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
