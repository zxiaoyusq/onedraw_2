using NUnit.Framework;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Input;
using OneStrokeDemon.Presentation;
using OneStrokeDemon.Tests.EditMode.T230;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699Z1
{
    /// <summary>窗口内不能误砍，提交只消费新增段，去重/炸弹截断不会被抬手绕过。</summary>
    public sealed class LiveStrokeGateTests
    {
        [Test]
        public void BladeAndInkResolveDifferentConfiguredProfiles()
        {
            var config=new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(),"test:T699Z1");
            var blade=StrokeTrailSettingsFactory.CreateStyle(config,ConfigIds.Stances.StanceBlade,ConfigIds.VfxCues.VfxSlash);
            var ink=StrokeTrailSettingsFactory.CreateStyle(config,ConfigIds.Stances.StanceTalisman,ConfigIds.VfxCues.VfxSlash);
            Assert.That(blade.StyleId,Is.Not.EqualTo(ink.StyleId));
            Assert.That(blade.TailLengthReferencePixels,Is.GreaterThan(0f));
            Assert.That(ink.TailLengthReferencePixels,Is.Zero);
            Assert.That(blade.BranchColor.a,Is.Zero);
            Assert.That(blade.LifetimeSeconds,Is.LessThan(ink.LifetimeSeconds));
            var feedback=CombatFeedbackSettings.Create(config);
            Assert.That(feedback.Get(CombatFeedbackType.BladeHit).TimeScale,Is.EqualTo(1f));
            Assert.That(feedback.Get(CombatFeedbackType.BladeArmorBreak).TimeScale,
                Is.LessThan(feedback.Get(CombatFeedbackType.BladeHit).TimeScale));
        }

        [Test]
        public void IncrementalQueryConsumesOnlyRequestedSegmentsAndKeepsStableOrder()
        {
            var query=new Query();
            var resolver=new StrokeHitResolver(new StrokeHitResolverSettings(4,8),query);
            var points=new[]{Vector2.zero,Vector2.right*100f,Vector2.right*200f};
            var gesture=GestureMatchResult.DirectStroke(1,"any",false,200f,0d);
            var hits=new HitRecord[4];
            int count=resolver.ResolveSegments(points,1,2,gesture,new StrokeHitRule("any",18f),2d,hits);
            Assert.That(query.Start,Is.EqualTo(points[1]));
            Assert.That(count,Is.EqualTo(2));
            Assert.That(hits[0].TargetId,Is.EqualTo(1));
            Assert.That(hits[1].TargetId,Is.EqualTo(2));
            Assert.That(hits[0].Timestamp,Is.EqualTo(2d));
            Assert.That(resolver.ResolveSegments(points,2,2,gesture,new StrokeHitRule("any",18f),3d,hits),Is.Zero);
        }

        private sealed class Target : IHittable
        {
            public Target(int id){HitTargetId=id;}
            public int HitTargetId {get;}
            public bool CanReceiveStrokeHit=>true;
        }
        private sealed class Query : IStrokeHitQuery
        {
            public Vector2 Start;
            public int QuerySegment(Vector2 start,Vector2 end,float radius,StrokeHitCandidate[] results)
            {
                Start=start;
                results[0]=new StrokeHitCandidate(new Target(2),false,0.8f);
                results[1]=new StrokeHitCandidate(new Target(1),false,0.2f);
                return 2;
            }
        }

        [Test]
        public void TouchWaitsForJoinWindowButQuickReleaseCanCommit()
        {
            var gate = new LiveStrokeGate(8, 8);
            gate.Begin(1, Vector2.zero, 1d, 0.25d);
            gate.Append(Vector2.right * 100f, 1.1d);
            Assert.That(gate.CanResolve(1.1d, 45f), Is.False);
            Assert.That(gate.CanResolve(1.25d, 45f), Is.False);
            Assert.That(gate.CanResolve(1.1d, 45f, released: true), Is.True);
            Assert.That(gate.CanResolve(1.26d, 45f), Is.True);
        }

        [Test]
        public void OnlyNewSegmentsCanHitAndSameTargetCannotBeHitTwice()
        {
            var gate = new LiveStrokeGate(8, 8);
            gate.Begin(1, Vector2.zero, 0d, 0d);
            gate.Append(Vector2.right * 100f, 0.1d);
            Assert.That(gate.CanResolve(0.1d, 45f), Is.True);
            Assert.That(gate.TryHit(7), Is.True);
            gate.ConsumeSegments();
            Assert.That(gate.CanResolve(10d, 45f, true), Is.False);
            gate.Append(Vector2.zero, 10d);
            Assert.That(gate.NextSegment, Is.EqualTo(1));
            Assert.That(gate.TryHit(7), Is.False);
            gate.Stop();
            Assert.That(gate.CanResolve(20d, 45f, true), Is.False);
            gate.Begin(2, Vector2.zero, 20d, 0d);
            Assert.That(gate.TryHit(7), Is.True);
            Assert.That(gate.Points.Count, Is.EqualTo(1));
        }

        [Test]
        public void HoldIsFrozenAtFirstMovementAndShortTapCannotHit()
        {
            var gate = new LiveStrokeGate(8, 8);
            gate.Begin(1, Vector2.zero, 0d, 0.25d);
            gate.Append(Vector2.right * 8f, 0.7d);
            Assert.That(gate.CanResolve(1d, 45f, true), Is.False);
            gate.Append(Vector2.right * 100f, 1d);
            Assert.That(gate.InitialHoldSeconds, Is.EqualTo(0.7d));
        }
    }
}
