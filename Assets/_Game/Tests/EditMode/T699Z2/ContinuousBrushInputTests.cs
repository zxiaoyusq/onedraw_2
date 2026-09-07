using System;
using NUnit.Framework;
using OneStrokeDemon.Input;
using OneStrokeDemon.Fields;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699Z2
{
    /// <summary>连续输入不创建完整历史快照，并保留真实物理笔边界与双指仲裁。</summary>
    public sealed class ContinuousBrushInputTests
    {
        [Test]
        public void StreamingCollectorNeverCompletesAtOldLimitsAndSecondFingerCancels()
        {
            var pointer = new Pointer();
            using var collector = new StrokeInputCollector(pointer, new StrokeSamplingSettings(2, 100, 8));
            int points = 0, completed = 0, ended = 0, canceled = 0;
            collector.StrokeStarted += _ => collector.StreamContinuously = true;
            collector.StrokePointAdded += _ => points++;
            collector.StrokeCompleted += _ => completed++;
            collector.StreamingStrokeEnded += _ => ended++;
            collector.StrokeCanceled += _ => canceled++;
            pointer.Send(1, PointerPhase.Began, 0, 0);
            for (int i = 1; i <= 1000; i++) pointer.Send(1, PointerPhase.Moved, i * 10, i * 0.01);
            Assert.That(points, Is.EqualTo(1000));
            Assert.That(completed, Is.Zero);
            Assert.That(collector.IsCollecting, Is.True);
            pointer.Send(1, PointerPhase.Ended, 10000, 11);
            Assert.That(ended, Is.EqualTo(1));
            pointer.Send(2, PointerPhase.Began, 0, 12);
            pointer.Send(2, PointerPhase.Moved, 10, 12.1);
            pointer.Send(3, PointerPhase.Began, 20, 12.2);
            pointer.Send(2, PointerPhase.Ended, 10, 12.3);
            pointer.Send(3, PointerPhase.Ended, 20, 12.3);
            Assert.That(canceled, Is.EqualTo(1));
            Assert.That(ended, Is.EqualTo(1));
        }

        private sealed class Pointer : IPointerInput
        {
            public event Action<PointerInputEvent> PointerChanged;
            public bool IsPointerActive => true;
            public int? ActivePointerId => 1;
            public PointerSource? ActiveSource => PointerSource.Touch;
            public void Cancel(PointerCancelReason reason) { }
            public void Send(int id, PointerPhase phase, float x, double time) => PointerChanged?.Invoke(
                new PointerInputEvent(id, PointerSource.Touch, phase, new Vector2(x, 0), new Vector2(x, 0), time, PointerCancelReason.None));
        }

        [Test]
        public void RollingGatePreservesHoldAndCumulativeHitsAcrossTenThousandSegments()
        {
            var gate = new LiveStrokeGate(8, 8);
            gate.Begin(1, Vector2.zero, 0, 0);
            for (int i = 1; i <= 10000; i++)
            {
                gate.Append(new Vector2(i * 10, 0), i, true);
                gate.TryHit(i);
                gate.ForgetReleasedTarget(i);
                gate.ConsumeSegments(); gate.DiscardConsumedPoints();
            }
            Assert.That(gate.Points.Count, Is.EqualTo(1));
            Assert.That(gate.InitialHoldSeconds, Is.EqualTo(1));
            Assert.That(gate.HitCount, Is.EqualTo(10000));
            Assert.That(gate.Length, Is.EqualTo(100000));
        }

        [Test]
        public void InkHotPathKeepsCapacityWithoutManagedAllocationsAfterWarmup()
        {
            var ink = new InkTrailRuntime(new InkTrailSettings(3, 0.5f, 8, 64, 1, 14));
            Action<double> tick = time => ink.CountStacks(Vector2.right, 0, time, out _);
            for (int i = 0; i < 100; i++) { ink.Add(1, Vector2.zero, Vector2.right * 100, true); ink.AdvanceTo(i, tick); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 100; i < 10100; i++) { ink.Add(1, Vector2.zero, Vector2.right * 100, true); ink.AdvanceTo(i, tick); }
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
            Assert.That(ink.Count, Is.LessThanOrEqualTo(64));
        }
    }
}
