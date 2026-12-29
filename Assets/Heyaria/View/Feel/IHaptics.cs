namespace Heyaria.View
{
    /// <summary>端末を振動させるもの。</summary>
    internal interface IHaptics
    {
        void Play(HapticKind kind);
    }

    internal enum HapticKind
    {
        Place,
        Refuse,
        Wish,
    }
}
