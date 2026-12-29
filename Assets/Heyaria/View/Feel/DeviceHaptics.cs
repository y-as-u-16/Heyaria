#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Heyaria.View
{
    /// <summary>iPhone の振動。エディタでは何もしない。</summary>
    internal sealed class DeviceHaptics : IHaptics
    {
        public void Play(HapticKind kind)
        {
            switch (kind)
            {
                case HapticKind.Place:
                    Tap(false, 0.6f);
                    break;
                case HapticKind.Refuse:
                    Tap(true, 0.4f);
                    Tap(true, 0.4f, 0.11f);
                    break;
                case HapticKind.Wish:
                    Tap(false, 0.5f, RoomFeel.WishDelay);
                    Tap(false, 0.8f, RoomFeel.WishDelay + 0.11f);
                    break;
            }
        }

        /// <param name="isCrisp">かたい手ごたえか。</param>
        /// <param name="strength">強さ。0 から 1。</param>
        /// <param name="delay">何秒あとか。</param>
        private static void Tap(bool isCrisp, float strength, float delay = 0f)
        {
#if UNITY_IOS && !UNITY_EDITOR
            HeyariaTap(isCrisp ? 1 : 0, strength, delay);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void HeyariaTap(int isCrisp, float strength, float delay);
#endif
    }
}
