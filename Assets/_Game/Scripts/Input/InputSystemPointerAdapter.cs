using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace OneStrokeDemon.Input
{
    /// <summary>轮询 Unity Input System 的全部触点或鼠标，并转发为统一指针事件。</summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class InputSystemPointerAdapter : MonoBehaviour, IPointerInput
    {
        /// <summary>统一鼠标左键使用的固定指针 ID。</summary>
        public const int MousePointerId = -1;

        private PointerInputProcessor processor;
        private Touchscreen activeTouchscreen;
        private Mouse activeMouse;
        private bool subscribedToDeviceChanges;
        private bool ownsEnhancedTouch;

        /// <summary>统一指针状态变化事件。</summary>
        public event Action<PointerInputEvent> PointerChanged;

        /// <summary>获取处理器当前是否持有至少一个活动指针。</summary>
        public bool IsPointerActive => processor != null && processor.IsPointerActive;

        /// <summary>获取最早开始且尚未结束的活动物理指针 ID。</summary>
        public int? ActivePointerId => processor?.ActivePointerId;

        /// <summary>获取当前活动输入来源。</summary>
        public PointerSource? ActiveSource => processor?.ActiveSource;

        /// <summary>获取当前活动物理指针数量。</summary>
        public int ActivePointerCount => processor?.ActivePointerCount ?? 0;

        /// <summary>获取初始化时绑定的参考分辨率。</summary>
        public Vector2 ReferenceResolution => processor == null
            ? throw new InvalidOperationException("Pointer adapter has not been initialized.")
            : converter.ReferenceResolution;

        private ReferencePixelConverter converter { get; set; }

        /// <summary>注入坐标、Safe Area 与 UI 起笔门，并开始监听设备变化。</summary>
        public void Initialize(
            ReferencePixelConverter referencePixelConverter,
            ISafeAreaProvider safeAreaProvider,
            IPointerUiBlocker uiBlocker)
        {
            if (processor != null)
            {
                throw new InvalidOperationException("Pointer adapter was already initialized.");
            }

            converter = referencePixelConverter ?? throw new ArgumentNullException(nameof(referencePixelConverter));
            processor = new PointerInputProcessor(converter, safeAreaProvider, uiBlocker);
            processor.PointerChanged += ForwardPointerEvent;
            SubscribeToDeviceChanges();
            EnableTouchHistory();
        }

        /// <summary>以未缩放时间取消全部活动指针，并清除物理设备所有权。</summary>
        public void Cancel(PointerCancelReason reason)
        {
            if (processor != null)
            {
                processor.Cancel(reason, Time.unscaledTimeAsDouble);
            }

            activeTouchscreen = null;
            activeMouse = null;
        }

        /// <summary>组件启用时恢复设备变化订阅。</summary>
        private void OnEnable()
        {
            SubscribeToDeviceChanges();
            EnableTouchHistory();
        }

        /// <summary>组件禁用时先取消活动笔迹，再解除设备变化订阅。</summary>
        private void OnDisable()
        {
            Cancel(PointerCancelReason.AdapterDisabled);
            UnsubscribeFromDeviceChanges();
            if (ownsEnhancedTouch)
            {
                EnhancedTouchSupport.Disable();
                ownsEnhancedTouch = false;
            }
        }

        /// <summary>销毁时解除所有订阅，并通知全局运行时释放当前适配器。</summary>
        private void OnDestroy()
        {
            UnsubscribeFromDeviceChanges();
            if (processor != null)
            {
                processor.PointerChanged -= ForwardPointerEvent;
            }

            PointerInputRuntime.Release(this);
        }

        /// <summary>应用失焦时取消全部活动指针，避免返回后续接旧手势。</summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                Cancel(PointerCancelReason.FocusLost);
            }
        }

        /// <summary>应用暂停时取消全部活动指针。</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Cancel(PointerCancelReason.ApplicationPaused);
            }
        }

        /// <summary>每帧更新全部触点；活动Touch组存在时不混入鼠标。</summary>
        private void Update()
        {
            if (processor == null)
            {
                return;
            }

            bool handledTouch = UpdateTouches();
            if (!handledTouch && processor.ActiveSource != PointerSource.Touch)
            {
                UpdateMouse();
            }
        }

        /// <summary>启用引用计数触摸历史；本适配器只释放自己持有的那一次Enable。</summary>
        private void EnableTouchHistory()
        {
            if (processor != null && isActiveAndEnabled && !ownsEnhancedTouch)
            {
                EnhancedTouchSupport.Enable();
                ownsEnhancedTouch = true;
            }
        }

        /// <summary>
        /// 使用保留Began/Ended的逐帧触摸视图。直接轮询Touchscreen槽位会丢失同一帧内的开始与移动，
        /// 导致手机触摸被当成从未开始，后续手势也无法完成。
        /// </summary>
        private bool UpdateTouches()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                if (processor.ActiveSource == PointerSource.Touch)
                {
                    Cancel(PointerCancelReason.DeviceDisconnected);
                    return true;
                }

                return false;
            }

            bool handled = processor.ActiveSource == PointerSource.Touch;
            double timestamp = Time.unscaledTimeAsDouble;
            var touches = EnhancedTouch.activeTouches;
            for (int index = 0; index < touches.Count; index += 1)
            {
                EnhancedTouch touch = touches[index];
                if (touch.screen != touchscreen) continue;
                UnityEngine.InputSystem.TouchPhase phase = touch.phase;
                int pointerId = touch.touchId;
                Vector2 position = touch.screenPosition;
                switch (phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began:
                        if (processor.TryBegin(pointerId, PointerSource.Touch, position, timestamp))
                        {
                            activeTouchscreen = touchscreen;
                            handled = true;
                        }
                        break;
                    case UnityEngine.InputSystem.TouchPhase.Moved:
                    case UnityEngine.InputSystem.TouchPhase.Stationary:
                        if (processor.TryMove(pointerId, PointerSource.Touch, position, timestamp))
                        {
                            handled = true;
                        }
                        break;
                    case UnityEngine.InputSystem.TouchPhase.Ended:
                        if (processor.TryEnd(pointerId, PointerSource.Touch, position, timestamp))
                        {
                            handled = true;
                        }
                        break;
                    case UnityEngine.InputSystem.TouchPhase.Canceled:
                        if (processor.TryCancel(
                                pointerId,
                                PointerSource.Touch,
                                PointerCancelReason.SystemCanceled,
                                timestamp))
                        {
                            handled = true;
                        }
                        break;
                }
            }

            if (processor.ActiveSource != PointerSource.Touch)
            {
                activeTouchscreen = null;
            }

            return handled;
        }

        /// <summary>在没有Touch组时维护唯一鼠标左键生命周期。</summary>
        private void UpdateMouse()
        {
            Mouse mouse = Mouse.current;
            if (processor.ActiveSource == PointerSource.Mouse)
            {
                if (mouse == null || !mouse.added)
                {
                    Cancel(PointerCancelReason.DeviceDisconnected);
                    return;
                }

                Vector2 position = mouse.position.ReadValue();
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    processor.TryEnd(
                        MousePointerId,
                        PointerSource.Mouse,
                        position,
                        Time.unscaledTimeAsDouble);
                    activeMouse = null;
                }
                else if (mouse.leftButton.isPressed)
                {
                    processor.TryMove(
                        MousePointerId,
                        PointerSource.Mouse,
                        position,
                        Time.unscaledTimeAsDouble);
                }

                return;
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                processor.TryBegin(
                    MousePointerId,
                    PointerSource.Mouse,
                    mouse.position.ReadValue(),
                    Time.unscaledTimeAsDouble))
            {
                activeMouse = mouse;
            }
        }

        /// <summary>活动设备被移除或断开时取消当前同源指针组。</summary>
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected)
            {
                return;
            }

            if (ReferenceEquals(device, activeTouchscreen) || ReferenceEquals(device, activeMouse))
            {
                Cancel(PointerCancelReason.DeviceDisconnected);
            }
        }

        /// <summary>在组件可用且尚未订阅时监听 Input System 设备变化。</summary>
        private void SubscribeToDeviceChanges()
        {
            if (subscribedToDeviceChanges || !isActiveAndEnabled)
            {
                return;
            }

            InputSystem.onDeviceChange += OnDeviceChange;
            subscribedToDeviceChanges = true;
        }

        /// <summary>幂等解除设备变化订阅。</summary>
        private void UnsubscribeFromDeviceChanges()
        {
            if (!subscribedToDeviceChanges)
            {
                return;
            }

            InputSystem.onDeviceChange -= OnDeviceChange;
            subscribedToDeviceChanges = false;
        }

        /// <summary>把纯处理器事件转发给运行时消费者。</summary>
        private void ForwardPointerEvent(PointerInputEvent pointerEvent)
        {
            PointerChanged?.Invoke(pointerEvent);
        }
    }
}
