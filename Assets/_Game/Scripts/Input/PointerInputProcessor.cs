using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>维护同源活动指针集合，并执行 Safe Area 转换与 UI 起笔门。</summary>
    internal sealed class PointerInputProcessor
    {
        private readonly ReferencePixelConverter converter;
        private readonly ISafeAreaProvider safeAreaProvider;
        private readonly IPointerUiBlocker uiBlocker;
        private readonly List<ActivePointer> activePointers = new List<ActivePointer>(4);

        /// <summary>创建使用指定坐标转换、Safe Area 与 UI 阻挡服务的处理器。</summary>
        public PointerInputProcessor(
            ReferencePixelConverter converter,
            ISafeAreaProvider safeAreaProvider,
            IPointerUiBlocker uiBlocker)
        {
            this.converter = converter ?? throw new ArgumentNullException(nameof(converter));
            this.safeAreaProvider = safeAreaProvider ?? throw new ArgumentNullException(nameof(safeAreaProvider));
            this.uiBlocker = uiBlocker ?? throw new ArgumentNullException(nameof(uiBlocker));
        }

        /// <summary>指针生命周期发生变化时发布统一事件。</summary>
        public event Action<PointerInputEvent> PointerChanged;

        /// <summary>获取当前是否存在活动指针。</summary>
        public bool IsPointerActive => activePointers.Count > 0;

        /// <summary>获取当前活动指针数量。</summary>
        public int ActivePointerCount => activePointers.Count;

        /// <summary>获取活动指针 ID。</summary>
        public int? ActivePointerId => activePointers.Count > 0 ? activePointers[0].PointerId : null;

        /// <summary>获取活动输入来源。</summary>
        public PointerSource? ActiveSource => activePointers.Count > 0 ? activePointers[0].Source : null;

        /// <summary>尝试取得指针所有权；允许多Touch，但拒绝重复ID、Mouse多开和Mouse/Touch混用。</summary>
        public bool TryBegin(
            int pointerId,
            PointerSource source,
            Vector2 screenPosition,
            double timestamp)
        {
            // UI 只在起笔时检查；合法起笔后的移动可跨过 UI 而保持连续。
            if (FindPointerIndex(pointerId, source) >= 0 ||
                !CanJoinSource(source) ||
                !converter.TryScreenToReference(
                    screenPosition,
                    safeAreaProvider.SafeArea,
                    out Vector2 referencePosition) ||
                uiBlocker.IsBlocked(screenPosition, pointerId))
            {
                return false;
            }

            var pointer = new ActivePointer(pointerId, source, screenPosition, referencePosition);
            activePointers.Add(pointer);
            PointerChanged?.Invoke(CreateEvent(pointer, PointerPhase.Began, timestamp, PointerCancelReason.None));
            return true;
        }

        /// <summary>更新属于当前所有者的指针，并把越界坐标夹紧到参考空间边缘。</summary>
        public bool TryMove(
            int pointerId,
            PointerSource source,
            Vector2 screenPosition,
            double timestamp)
        {
            int index = FindPointerIndex(pointerId, source);
            if (index < 0 || screenPosition == activePointers[index].LastScreenPosition ||
                !converter.TryScreenToReferenceClamped(
                    screenPosition,
                    safeAreaProvider.SafeArea,
                    out Vector2 referencePosition))
            {
                return false;
            }

            ActivePointer pointer = activePointers[index];
            pointer.LastScreenPosition = screenPosition;
            pointer.LastReferencePosition = referencePosition;
            PointerChanged?.Invoke(CreateEvent(pointer, PointerPhase.Moved, timestamp, PointerCancelReason.None));
            return true;
        }

        /// <summary>结束当前所有者；终点无效时仍使用最后一个合法坐标发布终止事件。</summary>
        public bool TryEnd(
            int pointerId,
            PointerSource source,
            Vector2 screenPosition,
            double timestamp)
        {
            int index = FindPointerIndex(pointerId, source);
            if (index < 0)
            {
                return false;
            }

            ActivePointer pointer = activePointers[index];
            if (converter.TryScreenToReferenceClamped(
                screenPosition,
                safeAreaProvider.SafeArea,
                out Vector2 referencePosition))
            {
                pointer.LastScreenPosition = screenPosition;
                pointer.LastReferencePosition = referencePosition;
            }

            // 先复制终止事件再移除状态，确保事件保留原指针 ID、来源与末坐标。
            PointerInputEvent pointerEvent = CreateEvent(
                pointer,
                PointerPhase.Ended,
                timestamp,
                PointerCancelReason.None);
            activePointers.RemoveAt(index);
            PointerChanged?.Invoke(pointerEvent);
            return true;
        }

        /// <summary>以明确原因取消指定活动指针；没有匹配指针时不发布。</summary>
        public bool TryCancel(
            int pointerId,
            PointerSource source,
            PointerCancelReason reason,
            double timestamp)
        {
            if (reason == PointerCancelReason.None)
            {
                throw new ArgumentException("A cancellation event requires a non-None reason.", nameof(reason));
            }

            int index = FindPointerIndex(pointerId, source);
            if (index < 0)
            {
                return false;
            }

            ActivePointer pointer = activePointers[index];
            activePointers.RemoveAt(index);
            PointerChanged?.Invoke(CreateEvent(pointer, PointerPhase.Canceled, timestamp, reason));
            return true;
        }

        /// <summary>以明确原因取消全部活动指针；没有活动指针时不重复发布。</summary>
        public bool Cancel(PointerCancelReason reason, double timestamp)
        {
            if (reason == PointerCancelReason.None)
            {
                throw new ArgumentException("A cancellation event requires a non-None reason.", nameof(reason));
            }

            if (activePointers.Count == 0)
            {
                return false;
            }

            var canceledEvents = new PointerInputEvent[activePointers.Count];
            for (int index = 0; index < activePointers.Count; index += 1)
            {
                canceledEvents[index] = CreateEvent(
                    activePointers[index],
                    PointerPhase.Canceled,
                    timestamp,
                    reason);
            }

            activePointers.Clear();
            for (int index = 0; index < canceledEvents.Length; index += 1)
            {
                PointerChanged?.Invoke(canceledEvents[index]);
            }

            return true;
        }

        /// <summary>判断指定来源是否可加入当前活动组。</summary>
        private bool CanJoinSource(PointerSource source)
        {
            if (activePointers.Count == 0)
            {
                return true;
            }

            if (activePointers[0].Source != source)
            {
                return false;
            }

            return source == PointerSource.Touch;
        }

        /// <summary>按ID和来源查找活动指针，避免不同设备ID碰撞。</summary>
        private int FindPointerIndex(int pointerId, PointerSource source)
        {
            for (int index = 0; index < activePointers.Count; index += 1)
            {
                ActivePointer pointer = activePointers[index];
                if (pointer.PointerId == pointerId && pointer.Source == source)
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>根据指定活动指针创建不可变统一事件。</summary>
        private PointerInputEvent CreateEvent(
            ActivePointer pointer,
            PointerPhase phase,
            double timestamp,
            PointerCancelReason cancelReason)
        {
            return new PointerInputEvent(
                pointer.PointerId,
                pointer.Source,
                phase,
                pointer.LastScreenPosition,
                pointer.LastReferencePosition,
                timestamp,
                cancelReason);
        }

        /// <summary>保存一个物理触点自己的末坐标，不与其他触点共享可变状态。</summary>
        private sealed class ActivePointer
        {
            public ActivePointer(
                int pointerId,
                PointerSource source,
                Vector2 lastScreenPosition,
                Vector2 lastReferencePosition)
            {
                PointerId = pointerId;
                Source = source;
                LastScreenPosition = lastScreenPosition;
                LastReferencePosition = lastReferencePosition;
            }

            public int PointerId { get; }
            public PointerSource Source { get; }
            public Vector2 LastScreenPosition { get; set; }
            public Vector2 LastReferencePosition { get; set; }
        }
    }
}
