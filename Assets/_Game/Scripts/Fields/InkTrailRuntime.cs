using System;
using UnityEngine;

namespace OneStrokeDemon.Fields
{
    /// <summary>有界环形墨段缓冲；可见中心线与伤害胶囊共享同一几何，不保存整场手绘历史。</summary>
    public sealed class InkTrailRuntime
    {
        /// <summary>一段墨的几何、物理笔身份和玩法出生时间。</summary>
        public struct Segment
        {
            public ulong StrokeId;
            public Vector2 Start, End;
            public double BornAt;
            public bool Committed;
        }
        private readonly Segment[] segments;
        private readonly ulong[] overlapStrokes;
        private int head;
        private double nextTick;
        public InkTrailRuntime(InkTrailSettings settings)
        {
            Settings = settings;
            segments = new Segment[settings.Capacity];
            overlapStrokes = new ulong[settings.MaxStacks];
            nextTick = settings.Interval;
        }
        public InkTrailSettings Settings { get; }
        public int Count { get; private set; }
        public double Time { get; private set; }
        public Segment GetSegment(int index) => segments[(head + index) % segments.Length];
        public float GetOpacity(int index) => Mathf.Clamp01(1f - (float)(Time - GetSegment(index).BornAt) / Settings.Lifetime);

        public void Add(ulong strokeId, Vector2 start, Vector2 end, bool committed)
        {
            if (strokeId == 0) throw new ArgumentOutOfRangeException(nameof(strokeId));
            if ((end - start).sqrMagnitude <= 0f) return;
            // 空场第一段从落笔时刻起计拍，避免与旧空场节拍错位而额外等待一整拍。
            if (Count == 0) nextTick = Time + Settings.Interval;
            if (Count == segments.Length) { head = (head + 1) % segments.Length; Count--; }
            segments[(head + Count++) % segments.Length] = new Segment
                { StrokeId = strokeId, Start = start, End = end, BornAt = Time, Committed = committed };
        }
        public void Commit(ulong strokeId)
        {
            for (int i = 0; i < Count; i++)
            {
                int slot = (head + i) % segments.Length;
                if (segments[slot].StrokeId == strokeId) segments[slot].Committed = true;
            }
        }
        public void CancelPending(ulong strokeId) => Remove(strokeId, true);
        public void RemoveStroke(ulong strokeId) => Remove(strokeId, false);
        private void Remove(ulong id, bool pendingOnly)
        {
            int kept = 0;
            for (int i = 0; i < Count; i++)
            {
                Segment value = GetSegment(i);
                if (value.StrokeId == id && (!pendingOnly || !value.Committed)) continue;
                segments[(head + kept++) % segments.Length] = value;
            }
            Count = kept;
        }

        /// <summary>按全局节拍查询当时仍有效的墨，暂停不推进；空场跨长时间直接跳过，不追补过期伤害。</summary>
        public void AdvanceTo(double timestamp, Action<double> onTick)
        {
            if (!double.IsFinite(timestamp) || timestamp < Time) throw new ArgumentOutOfRangeException(nameof(timestamp));
            while (nextTick <= timestamp)
            {
                Time = nextTick;
                Expire();
                if (Count == 0) { nextTick = timestamp + Settings.Interval; break; }
                onTick(nextTick);
                nextTick += Settings.Interval;
            }
            Time = timestamp;
            Expire();
        }
        private void Expire()
        {
            while (Count > 0 && Time - GetSegment(0).BornAt >= Settings.Lifetime)
            { head = (head + 1) % segments.Length; Count--; }
        }

        /// <summary>相邻墨段或同笔回涂只算一层。新刷炸弹可排除出生前旧墨，避免被动反噬。</summary>
        public int CountStacks(Vector2 center, float radius, double timestamp, out ulong firstStroke,
            double newerThan = double.NegativeInfinity)
        {
            int count = 0; firstStroke = 0;
            float reach = Settings.Radius + radius;
            for (int i = 0; i < Count; i++)
            {
                Segment segment = GetSegment(i);
                double age = timestamp - segment.BornAt;
                if (!segment.Committed || age < Settings.Interval || age >= Settings.Lifetime ||
                    segment.BornAt <= newerThan) continue;
                Vector2 delta = segment.End - segment.Start;
                Vector2 closest = segment.Start + delta * Mathf.Clamp01(Vector2.Dot(center - segment.Start, delta) / delta.sqrMagnitude);
                if ((center - closest).sqrMagnitude > reach * reach) continue;
                bool duplicate = false;
                for (int j = 0; j < count; j++) if (overlapStrokes[j] == segment.StrokeId) duplicate = true;
                if (duplicate) continue;
                overlapStrokes[count++] = segment.StrokeId;
                if (count == 1) firstStroke = segment.StrokeId;
                if (count == Settings.MaxStacks) break;
            }
            return count;
        }
        public void Clear() { Count = 0; head = 0; nextTick = Time + Settings.Interval; }
    }
}
