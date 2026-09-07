using NUnit.Framework;
using OneStrokeDemon.Fields;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699Z2
{
    /// <summary>逐段寿命、仲裁、叠加与有界长划的纯规则验收。</summary>
    public sealed class InkTrailTests
    {
        private static InkTrailRuntime Create(int capacity = 8, int stacks = 1) =>
            new InkTrailRuntime(new InkTrailSettings(3f, 0.5f, 8, capacity, stacks, 14f));

        [Test]
        public void PendingInkCannotDamageAndOverlapCountsDistinctStrokesOnly()
        {
            var ink = Create();
            ink.Add(1, Vector2.zero, Vector2.right * 100, false);
            Assert.That(ink.CountStacks(new Vector2(50, 0), 0, 1, out _), Is.Zero);
            ink.Commit(1);
            ink.Add(1, Vector2.zero, Vector2.right * 100, true);
            ink.Add(2, Vector2.zero, Vector2.right * 100, true);
            Assert.That(ink.CountStacks(new Vector2(50, 0), 0, 0.49, out _), Is.Zero);
            Assert.That(ink.CountStacks(new Vector2(50, 0), 0, 0.5, out _), Is.EqualTo(1));
            Assert.That(ink.CountStacks(new Vector2(50, 15), 0, 0.5, out _), Is.Zero);
            Assert.That(ink.CountStacks(new Vector2(50, 15), 1, 0.5, out _), Is.EqualTo(1));
        }

        [Test]
        public void DifferentAgeSegmentsFadeAndExpireIndependently()
        {
            var ink = Create();
            ink.Add(1, Vector2.zero, Vector2.right * 100, true);
            ink.AdvanceTo(2, _ => { });
            ink.Add(1, Vector2.up * 100, new Vector2(100, 100), true);
            Assert.That(ink.GetOpacity(0), Is.EqualTo(1f / 3f).Within(0.0001f));
            Assert.That(ink.GetOpacity(1), Is.EqualTo(1f));
            ink.AdvanceTo(3, _ => { });
            Assert.That(ink.Count, Is.EqualTo(1));
            Assert.That(ink.CountStacks(new Vector2(50, 0), 0, 3, out _), Is.Zero);
            Assert.That(ink.CountStacks(new Vector2(50, 100), 0, 3, out _), Is.EqualTo(1));
        }

        [Test]
        public void PauseHasNoTicksAndLongGapDoesNotDamageAfterExpiry()
        {
            var ink = Create();
            ink.Add(1, Vector2.zero, Vector2.right * 100, true);
            int damagingTicks = 0;
            System.Action<double> tick = time => damagingTicks += ink.CountStacks(Vector2.right * 50, 0, time, out _);
            ink.AdvanceTo(0, tick);
            Assert.That(damagingTicks, Is.Zero);
            ink.AdvanceTo(1000, tick);
            Assert.That(damagingTicks, Is.EqualTo(5));
            Assert.That(ink.Count, Is.Zero);
            ink.Clear();
            Assert.That(ink.Count, Is.Zero);
        }

        [Test]
        public void CapacityEvictsOldestWithoutConnectingSeparateStrokes()
        {
            var ink = Create(4, 2);
            for (int i = 0; i < 10000; i++)
                ink.Add((ulong)i + 1, new Vector2(i, 100), new Vector2(i + 1, 100), true);
            Assert.That(ink.Count, Is.EqualTo(4));
            Assert.That(ink.GetSegment(0).StrokeId, Is.EqualTo(9997UL));
            Assert.That(ink.CountStacks(new Vector2(5000, 100), 0, 1, out _), Is.Zero);
            Assert.That(ink.CountStacks(new Vector2(9999, 100), 0, 1, out _), Is.EqualTo(2));
            ink.RemoveStroke(9997);
            Assert.That(ink.Count, Is.EqualTo(3));
        }

        [Test]
        public void FirstInkAfterEmptyTimeStartsItsOwnFullInterval()
        {
            var ink = Create();
            ink.AdvanceTo(0.13, _ => { });
            ink.Add(1, Vector2.zero, Vector2.right * 100, true);
            int damage = 0;
            System.Action<double> tick = time => damage += ink.CountStacks(Vector2.right * 50, 0, time, out _);
            ink.AdvanceTo(0.62, tick);
            Assert.That(damage, Is.Zero);
            ink.AdvanceTo(0.64, tick);
            Assert.That(damage, Is.EqualTo(1));
        }

        [Test]
        public void BombBirthExcludesOlderInkAndCancelOnlyRemovesPendingInk()
        {
            var ink = Create();
            ink.Add(1, Vector2.zero, Vector2.right * 100, true);
            Assert.That(ink.CountStacks(Vector2.right * 50, 0, 1, out _, newerThan: 0), Is.Zero);
            ink.AdvanceTo(0.1, _ => { });
            ink.Add(2, Vector2.zero, Vector2.right * 100, false);
            ink.CancelPending(2);
            Assert.That(ink.Count, Is.EqualTo(1));
            ink.Add(3, Vector2.zero, Vector2.right * 100, true);
            Assert.That(ink.CountStacks(Vector2.right * 50, 0, 1, out ulong id, newerThan: 0), Is.EqualTo(1));
            Assert.That(id, Is.EqualTo(3UL));
        }
    }
}
