using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Finger = Heyaria.View.Finger;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Heyaria.View
{
    /// <summary>Input System のタッチを <see cref="Finger"/> に直す。</summary>
    internal static class TouchInput
    {
        public static void Enable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
            // エディタでは、マウスを 1 本の指として扱う
            TouchSimulation.Enable();
#endif
        }

        public static void Disable()
        {
#if UNITY_EDITOR
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        public static void ReadInto(List<Finger> fingers)
        {
            fingers.Clear();
            foreach (var touch in Touch.activeTouches) fingers.Add(new Finger(touch.touchId, touch.screenPosition, ToPhase(touch.phase)));
        }

        private static FingerPhase ToPhase(TouchPhase phase)
        {
            switch (phase)
            {
                case TouchPhase.Ended: return FingerPhase.Lifted;
                case TouchPhase.Canceled: return FingerPhase.Canceled;
                default: return FingerPhase.Touching;
            }
        }
    }
}
