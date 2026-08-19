using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Input;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699W
{
    [Category("MultiTouchGesture")]
    [Category("T699X1")]
    [Category("T699X2")]
    public sealed class MultiTouchGestureInputTests
    {
        [Test]
        public void RecognizerMatchesTheThreeConfiguredTwoFingerMotionSignatures()
        {
            var recognizer = CreateRecognizer();

            Assert.That(recognizer.TryMatch(TwoFingerDown(), out MultiTouchGestureMatchResult defense), Is.True);
            Assert.That(defense.GestureId, Is.EqualTo("gesture_two_down_defense"));
            Assert.That(defense.FingerCount, Is.EqualTo(2));
            AssertVector(defense.StartCenter, new Vector2(400f, 700f));
            AssertVector(defense.EndCenter, new Vector2(400f, 400f));
            Assert.That(defense.SwipeBounds, Is.EqualTo(Rect.MinMaxRect(300f, 400f, 500f, 700f)));
            Assert.That(defense.TraceId, Is.Zero);
            Assert.That(defense.RepresentativePath, Has.Count.EqualTo(2));
            AssertVector(defense.RepresentativePath[0], defense.StartCenter);
            AssertVector(defense.RepresentativePath[1], defense.EndCenter);

            Assert.That(recognizer.TryMatch(TwoFingerPinchIn(), out MultiTouchGestureMatchResult slow), Is.True);
            Assert.That(slow.GestureId, Is.EqualTo("gesture_two_pinch_in_slow"));
            Assert.That(slow.FingerCount, Is.EqualTo(2));
            Assert.That(slow.Direction, Is.EqualTo(MultiTouchGestureDirection.PinchIn));

            Assert.That(recognizer.TryMatch(TwoFingerUp(), out MultiTouchGestureMatchResult damage), Is.True);
            Assert.That(damage.GestureId, Is.EqualTo("gesture_two_up_damage"));
            Assert.That(damage.Direction, Is.EqualTo(MultiTouchGestureDirection.Up));
        }

        [Test]
        public void ThreeFingerSwipeDoesNotFallBackToAnyTwoFingerRule()
        {
            var recognizer = CreateRecognizer();

            Assert.That(recognizer.TryMatch(ThreeFingerDown(), out _), Is.False);
        }

        [Test]
        public void PinchInRejectsParallelShortAsymmetricAndOffAxisMotion()
        {
            var recognizer = CreateRecognizer();
            var invalidCases = new[]
            {
                new[]
                {
                    Sample(1, 220f, 500f, 270f, 500f, 1d, 1.5d),
                    Sample(2, 580f, 500f, 530f, 500f, 1.05d, 1.55d),
                },
                new[]
                {
                    Sample(1, 220f, 500f, 420f, 500f, 1d, 1.5d),
                    Sample(2, 580f, 500f, 780f, 500f, 1.05d, 1.55d),
                },
                new[]
                {
                    Sample(1, 220f, 500f, 220f, 500f, 1d, 1.5d),
                    Sample(2, 580f, 500f, 380f, 500f, 1.05d, 1.55d),
                },
                new[]
                {
                    Sample(1, 220f, 500f, 320f, 570f, 1d, 1.5d),
                    Sample(2, 580f, 500f, 480f, 570f, 1.05d, 1.55d),
                },
            };

            for (int index = 0; index < invalidCases.Length; index += 1)
            {
                Assert.That(
                    recognizer.TryMatch(invalidCases[index], out _),
                    Is.False,
                    $"Invalid PinchIn case {index} must be rejected.");
            }
        }

        [Test]
        public void RecognizerRejectsTimingDirectionDistanceDriftSpacingAndCrossingViolations()
        {
            var recognizer = CreateRecognizer();
            var invalidCases = new[]
            {
                new[]
                {
                    Sample(1, 300f, 700f, 300f, 400f, 1d, 1.5d),
                    Sample(2, 500f, 700f, 500f, 400f, 1.2d, 1.55d),
                },
                new[]
                {
                    Sample(1, 300f, 700f, 300f, 400f, 1d, 1.5d),
                    Sample(2, 500f, 700f, 500f, 400f, 1.05d, 1.8d),
                },
                new[]
                {
                    Sample(1, 300f, 700f, 300f, 400f, 1d, 1.5d),
                    Sample(2, 500f, 700f, 500f, 900f, 1.05d, 1.55d),
                },
                new[]
                {
                    Sample(1, 300f, 700f, 300f, 570f, 1d, 1.5d),
                    Sample(2, 500f, 700f, 500f, 570f, 1.05d, 1.55d),
                },
                new[]
                {
                    Sample(1, 300f, 700f, 410f, 400f, 1d, 1.5d, 110f),
                    Sample(2, 500f, 700f, 610f, 400f, 1.05d, 1.55d, 110f),
                },
                new[]
                {
                    Sample(1, 300f, 700f, 300f, 400f, 1d, 1.5d),
                    Sample(2, 340f, 700f, 340f, 400f, 1.05d, 1.55d),
                },
                new[]
                {
                    Sample(1, 300f, 700f, 520f, 400f, 1d, 1.5d, 220f),
                    Sample(2, 500f, 700f, 280f, 400f, 1.05d, 1.55d, 220f),
                },
            };

            for (int index = 0; index < invalidCases.Length; index += 1)
            {
                Assert.That(
                    recognizer.TryMatch(invalidCases[index], out _),
                    Is.False,
                    $"Invalid multi-touch case {index} must be rejected.");
            }
        }

        [Test]
        public void SecondFingerCancelsSingleStrokeAndGroupProducesOnlyMultiTouchResult()
        {
            var pointer = new FakePointerInput();
            using var strokes = new StrokeInputCollector(
                pointer,
                new StrokeSamplingSettings(1f, 2000f, 32));
            using var gestures = new MultiTouchGestureCollector(
                pointer,
                CreateRecognizer(),
                new StrokeSamplingSettings(1f, 2000f, 32));
            var completed = new List<StrokeData>();
            var canceled = new List<StrokeCanceledEvent>();
            var matched = new List<MultiTouchGestureMatchResult>();
            var traceIds = new List<ulong>();
            var tracePoints = new List<Vector2>();
            strokes.StrokeCompleted += completed.Add;
            strokes.StrokeCanceled += canceled.Add;
            gestures.GestureMatched += matched.Add;
            gestures.TraceStarted += (traceId, points) =>
            {
                traceIds.Add(traceId);
                for (int index = 0; index < points.Count; index += 1)
                {
                    tracePoints.Add(points[index]);
                }
            };
            gestures.TracePointAdded += (_, point) => tracePoints.Add(point);

            pointer.Emit(Event(1, PointerPhase.Began, new Vector2(300f, 700f), 1d));
            pointer.Emit(Event(1, PointerPhase.Moved, new Vector2(300f, 650f), 1.03d));
            pointer.Emit(Event(2, PointerPhase.Began, new Vector2(500f, 700f), 1.05d));
            pointer.Emit(Event(1, PointerPhase.Moved, new Vector2(300f, 400f), 1.3d));
            pointer.Emit(Event(2, PointerPhase.Moved, new Vector2(500f, 400f), 1.32d));
            pointer.Emit(Event(1, PointerPhase.Ended, new Vector2(300f, 400f), 1.5d));
            pointer.Emit(Event(2, PointerPhase.Ended, new Vector2(500f, 400f), 1.55d));

            Assert.That(completed, Is.Empty);
            Assert.That(canceled.Count, Is.EqualTo(1));
            Assert.That(canceled[0].Reason, Is.EqualTo(PointerCancelReason.MultiTouchGesture));
            Assert.That(matched.Count, Is.EqualTo(1));
            Assert.That(matched[0].GestureId, Is.EqualTo("gesture_two_down_defense"));
            Assert.That(traceIds, Has.Count.EqualTo(1), "双指竖滑只能建立一条中点轨迹。");
            Assert.That(traceIds[0] & (1UL << 63), Is.Not.Zero);
            Assert.That(matched[0].TraceId, Is.EqualTo(traceIds[0]));
            Assert.That(matched[0].RepresentativePath, Has.Count.EqualTo(tracePoints.Count));
            for (int index = 0; index < tracePoints.Count; index += 1)
            {
                AssertVector(tracePoints[index], matched[0].RepresentativePath[index]);
                Assert.That(tracePoints[index].x, Is.EqualTo(400f).Within(0.001f));
            }

            pointer.Emit(Event(3, PointerPhase.Began, new Vector2(700f, 500f), 2d));
            pointer.Emit(Event(3, PointerPhase.Moved, new Vector2(800f, 500f), 2.1d));
            pointer.Emit(Event(3, PointerPhase.Ended, new Vector2(900f, 500f), 2.2d));

            Assert.That(completed.Count, Is.EqualTo(1),
                "A new single stroke must work after the full multi-touch group terminates.");
            Assert.That(completed[0].StrokeId, Is.EqualTo(2));
        }

        [Test]
        public void CanceledFingerRejectsWholeGroupAndDoesNotLeaveCollectorTracking()
        {
            var pointer = new FakePointerInput();
            using var collector = new MultiTouchGestureCollector(
                pointer,
                CreateRecognizer(),
                new StrokeSamplingSettings(1f, 2000f, 32));
            var matched = new List<MultiTouchGestureMatchResult>();
            collector.GestureMatched += matched.Add;

            pointer.Emit(Event(1, PointerPhase.Began, new Vector2(300f, 700f), 1d));
            pointer.Emit(Event(2, PointerPhase.Began, new Vector2(500f, 700f), 1.05d));
            pointer.Emit(Event(
                1,
                PointerPhase.Canceled,
                new Vector2(300f, 400f),
                1.5d,
                PointerCancelReason.FocusLost));
            pointer.Emit(Event(
                2,
                PointerPhase.Canceled,
                new Vector2(500f, 400f),
                1.5d,
                PointerCancelReason.FocusLost));

            Assert.That(matched, Is.Empty);
            Assert.That(collector.IsTracking, Is.False);
        }

        private static MultiTouchGestureRecognizer CreateRecognizer()
        {
            return new MultiTouchGestureRecognizer(new[]
            {
                Rule("gesture_two_down_defense", 2, MultiTouchGestureDirection.Down),
                Rule("gesture_two_pinch_in_slow", 2, MultiTouchGestureDirection.PinchIn),
                Rule("gesture_two_up_damage", 2, MultiTouchGestureDirection.Up),
            });
        }

        private static MultiTouchGestureRule Rule(
            string id,
            int fingerCount,
            MultiTouchGestureDirection direction)
        {
            return new MultiTouchGestureRule(
                id,
                fingerCount,
                direction,
                joinWindowSeconds: 0.12d,
                releaseSkewSeconds: 0.12d,
                minimumTravelReferencePixels: 180f,
                maximumOffAxisDriftReferencePixels: 80f,
                directionToleranceDegrees: 20f,
                minimumFingerSpacingReferencePixels: 80f,
                maximumFingerSpacingReferencePixels: 360f);
        }

        private static MultiTouchGestureSample[] TwoFingerDown()
        {
            return new[]
            {
                Sample(1, 300f, 700f, 300f, 400f, 1d, 1.5d),
                Sample(2, 500f, 700f, 500f, 400f, 1.05d, 1.55d),
            };
        }

        private static MultiTouchGestureSample[] ThreeFingerDown()
        {
            return new[]
            {
                Sample(1, 260f, 700f, 260f, 400f, 1d, 1.5d),
                Sample(2, 400f, 700f, 400f, 400f, 1.04d, 1.54d),
                Sample(3, 540f, 700f, 540f, 400f, 1.08d, 1.58d),
            };
        }

        private static MultiTouchGestureSample[] TwoFingerPinchIn()
        {
            return new[]
            {
                Sample(1, 220f, 500f, 320f, 500f, 1d, 1.5d),
                Sample(2, 580f, 500f, 480f, 500f, 1.05d, 1.55d),
            };
        }

        private static MultiTouchGestureSample[] TwoFingerUp()
        {
            return new[]
            {
                Sample(1, 300f, 300f, 300f, 620f, 1d, 1.5d),
                Sample(2, 500f, 300f, 500f, 620f, 1.05d, 1.55d),
            };
        }

        private static MultiTouchGestureSample Sample(
            int pointerId,
            float startX,
            float startY,
            float endX,
            float endY,
            double startedAt,
            double endedAt,
            float maximumHorizontalDeviation = 0f)
        {
            return new MultiTouchGestureSample(
                pointerId,
                new Vector2(startX, startY),
                new Vector2(endX, endY),
                startedAt,
                endedAt,
                maximumHorizontalDeviation);
        }

        private static PointerInputEvent Event(
            int pointerId,
            PointerPhase phase,
            Vector2 position,
            double timestamp,
            PointerCancelReason reason = PointerCancelReason.None)
        {
            return new PointerInputEvent(
                pointerId,
                PointerSource.Touch,
                phase,
                position,
                position,
                timestamp,
                reason);
        }

        private static void AssertVector(Vector2 actual, Vector2 expected)
        {
            Assert.That(Vector2.Distance(actual, expected), Is.LessThan(0.001f));
        }

        private sealed class FakePointerInput : IPointerInput
        {
            private readonly List<int> activePointerIds = new List<int>();

            public event Action<PointerInputEvent> PointerChanged;

            public bool IsPointerActive => activePointerIds.Count > 0;
            public int? ActivePointerId => activePointerIds.Count > 0 ? activePointerIds[0] : null;
            public PointerSource? ActiveSource => activePointerIds.Count > 0 ? PointerSource.Touch : null;

            public void Cancel(PointerCancelReason reason)
            {
                var ids = activePointerIds.ToArray();
                for (int index = 0; index < ids.Length; index += 1)
                {
                    Emit(Event(ids[index], PointerPhase.Canceled, Vector2.zero, 0d, reason));
                }
            }

            public void Emit(PointerInputEvent pointerEvent)
            {
                if (pointerEvent.Phase == PointerPhase.Began)
                {
                    activePointerIds.Add(pointerEvent.PointerId);
                }
                else if (pointerEvent.IsTerminal)
                {
                    activePointerIds.Remove(pointerEvent.PointerId);
                }

                PointerChanged?.Invoke(pointerEvent);
            }
        }
    }
}
