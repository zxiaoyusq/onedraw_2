using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Tests.EditMode.T230;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699O
{
    [Category("T699O")]
    public sealed class SquareGestureAndFieldRuntimeTests
    {
        private GameplayConfigService config;
        private GestureClassifier classifier;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), RuntimeConfigTestFixture.Source);
            classifier = new GestureClassifier(GestureRuleSetFactory.FromConfig(config));
        }

        [Test]
        public void RectangleAndSlantedQuadrilateralMatchSquare()
        {
            GestureMatchResult rectangle = classifier.Classify(CreateGeometry(new[]
            {
                new Vector2(100f, 100f),
                new Vector2(250f, 106f),
                new Vector2(420f, 110f),
                new Vector2(428f, 210f),
                new Vector2(424f, 310f),
                new Vector2(250f, 305f),
                new Vector2(92f, 300f),
                new Vector2(96f, 205f),
                new Vector2(102f, 103f),
            }));
            GestureMatchResult slanted = classifier.Classify(CreateGeometry(new[]
            {
                new Vector2(120f, 90f),
                new Vector2(245f, 116f),
                new Vector2(370f, 142f),
                new Vector2(402f, 240f),
                new Vector2(435f, 338f),
                new Vector2(310f, 314f),
                new Vector2(182f, 288f),
                new Vector2(150f, 190f),
                new Vector2(122f, 93f),
            }));

            AssertSquare(rectangle);
            AssertSquare(slanted);
        }

        [Test]
        public void CircleTriangleAndOpenPolylineDoNotMatchSquare()
        {
            GestureRule squareRule = FindRule(
                GestureRuleSetFactory.FromConfig(config),
                ConfigIds.StrokeRules.StrokeSquare);
            StrokeGeometryData circle = CreateGeometry(CreateCircle(new Vector2(260f, 220f), 120f, 32));
            StrokeGeometryData triangle = CreateGeometry(new[]
            {
                new Vector2(80f, 80f),
                new Vector2(410f, 90f),
                new Vector2(245f, 350f),
                new Vector2(82f, 82f),
            });
            StrokeGeometryData open = CreateGeometry(new[]
            {
                new Vector2(90f, 90f),
                new Vector2(410f, 90f),
                new Vector2(410f, 310f),
                new Vector2(90f, 310f),
            });

            Assert.That(TryMatchSquare(circle, squareRule), Is.False);
            Assert.That(TryMatchSquare(triangle, squareRule), Is.False);
            Assert.That(TryMatchSquare(open, squareRule), Is.False);
            Assert.That(classifier.Classify(circle).GestureType, Is.EqualTo(GestureType.Circle));
            Assert.That(classifier.Classify(triangle).GestureType, Is.EqualTo(GestureType.Triangle));
        }

        [Test]
        public void ClassificationCarriesImmutableSpatialDataFromTheProcessedPointSet()
        {
            StrokeGeometryData geometry = CreateGeometry(new[]
            {
                new Vector2(100f, 120f),
                new Vector2(420f, 130f),
                new Vector2(430f, 310f),
                new Vector2(90f, 300f),
                new Vector2(102f, 122f),
            });

            GestureMatchResult result = classifier.Classify(geometry);
            GestureSpatialResult spatial = result.SpatialResult;

            AssertSquare(result);
            Assert.That(spatial.IsValid, Is.True);
            Assert.That(spatial.GestureType, Is.EqualTo(GestureType.Square));
            Assert.That(spatial.MinimumReferencePixels, Is.EqualTo(new Vector2(90f, 120f)));
            Assert.That(spatial.MaximumReferencePixels, Is.EqualTo(new Vector2(430f, 310f)));
            Assert.That(spatial.CenterReferencePixels, Is.EqualTo(new Vector2(260f, 215f)));
            Assert.That(spatial.VertexCount, Is.EqualTo(4));
            for (int index = 0; index < spatial.VertexCount; index++)
            {
                Assert.That(geometry.Points, Does.Contain(spatial.GetVertex(index)));
            }

            float expectedRadius = 0f;
            for (int index = 0; index < geometry.PointCount; index++)
            {
                expectedRadius = Math.Max(
                    expectedRadius,
                    Vector2.Distance(spatial.CenterReferencePixels, geometry.Points[index]));
            }

            Assert.That(spatial.RadiusReferencePixels, Is.EqualTo(expectedRadius).Within(0.001f));
            Assert.Throws<ArgumentOutOfRangeException>(() => spatial.GetVertex(4));
        }

        [Test]
        public void ConfiguredFieldsReplacePauseExpireAndRestartWithoutLeases()
        {
            GestureMatchResult firstSquare = classifier.Classify(CreateGeometry(new[]
            {
                new Vector2(100f, 100f),
                new Vector2(420f, 100f),
                new Vector2(420f, 300f),
                new Vector2(100f, 300f),
                new Vector2(102f, 102f),
            }));
            GestureMatchResult secondSquare = classifier.Classify(CreateGeometry(new[]
            {
                new Vector2(500f, 200f),
                new Vector2(820f, 200f),
                new Vector2(820f, 400f),
                new Vector2(500f, 400f),
                new Vector2(502f, 202f),
            }));
            GestureMatchResult circle = classifier.Classify(CreateGeometry(
                CreateCircle(new Vector2(850f, 500f), 130f, 32)));
            using var runtime = new PersistentFieldRuntime(config);

            Assert.That(runtime.TryActivate(GestureType.Square, firstSquare.SpatialResult), Is.True);
            Assert.That(runtime.ActiveCount, Is.EqualTo(1));
            Assert.That(runtime.TryGetActive(GestureType.Square, out PersistentFieldSnapshot beforePause), Is.True);
            runtime.Advance(0f);
            Assert.That(runtime.TryGetActive(GestureType.Square, out PersistentFieldSnapshot afterPause), Is.True);
            Assert.That(afterPause.RemainingSeconds, Is.EqualTo(beforePause.RemainingSeconds));

            runtime.Advance(1.25f);
            Assert.That(runtime.TryActivate(GestureType.Square, secondSquare.SpatialResult), Is.True);
            Assert.That(runtime.ActiveCount, Is.EqualTo(1));
            Assert.That(runtime.TryGetActive(GestureType.Square, out PersistentFieldSnapshot replaced), Is.True);
            Assert.That(replaced.RemainingSeconds, Is.EqualTo(6f));
            Assert.That(replaced.SpatialResult.CenterReferencePixels,
                Is.EqualTo(secondSquare.SpatialResult.CenterReferencePixels));

            Assert.That(runtime.TryActivate(GestureType.Circle, circle.SpatialResult), Is.True);
            Assert.That(runtime.ActiveCount, Is.EqualTo(2));
            runtime.Advance(6f);
            Assert.That(runtime.ActiveCount, Is.Zero);
            Assert.That(runtime.GetPoolSnapshot().ActiveCount, Is.Zero);

            runtime.TryActivate(GestureType.Square, firstSquare.SpatialResult);
            runtime.TryActivate(GestureType.Circle, circle.SpatialResult);
            uint generation = runtime.GetPoolSnapshot().Generation;
            Assert.That(runtime.Restart().ReleasedCount, Is.EqualTo(2));
            Assert.That(runtime.GetPoolSnapshot().Generation, Is.Not.EqualTo(generation));
            Assert.That(runtime.GetPoolSnapshot().ActiveCount, Is.Zero);
        }

        private static void AssertSquare(GestureMatchResult result)
        {
            Assert.That(result.IsMatch, Is.True);
            Assert.That(result.RuleId, Is.EqualTo(ConfigIds.StrokeRules.StrokeSquare));
            Assert.That(result.GestureType, Is.EqualTo(GestureType.Square));
            Assert.That(result.SpatialResult.VertexCount, Is.EqualTo(4));
        }

        private static bool TryMatchSquare(StrokeGeometryData geometry, GestureRule rule)
        {
            return SquareGestureMatcher.TryMatch(
                geometry.Points,
                rule.CloseDistanceReferencePixels,
                rule.MinimumAreaReferencePixelsSquared,
                rule.ShapeFitToleranceReferencePixels,
                rule.MinimumCornerAngleDegrees,
                out SquareGestureMatch _);
        }

        private static GestureRule FindRule(IReadOnlyList<GestureRule> rules, string ruleId)
        {
            for (int index = 0; index < rules.Count; index++)
            {
                if (string.Equals(rules[index].RuleId, ruleId, StringComparison.Ordinal))
                {
                    return rules[index];
                }
            }

            Assert.Fail($"Missing gesture rule '{ruleId}'.");
            return null;
        }

        private static StrokeGeometryData CreateGeometry(Vector2[] points)
        {
            var sampler = new StrokeSampler(new StrokeSamplingSettings(0.001f, 100000f, 256));
            sampler.Begin(6990, points[0], 0d);
            for (int index = 1; index < points.Length - 1; index++)
            {
                sampler.AddPoint(points[index], index * 0.05d);
            }

            StrokeData stroke = sampler.End(points[points.Length - 1], (points.Length - 1) * 0.05d);
            return StrokeGeometry.Process(stroke, new StrokeGeometrySettings(0f, 256));
        }

        private static Vector2[] CreateCircle(Vector2 center, float radius, int segments)
        {
            var points = new Vector2[segments + 1];
            for (int index = 0; index <= segments; index++)
            {
                float angle = index * Mathf.PI * 2f / segments;
                points[index] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }

            points[points.Length - 1] = points[0];
            return points;
        }
    }
}
