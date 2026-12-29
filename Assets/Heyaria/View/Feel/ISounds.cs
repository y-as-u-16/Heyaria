namespace Heyaria.View
{
    /// <summary>効果音を鳴らすもの。</summary>
    internal interface ISounds
    {
        /// <param name="kind">鳴らす音。</param>
        /// <param name="pitch">音の高さ。1 が元の高さ。</param>
        /// <param name="delay">何秒あとに鳴らすか。</param>
        void Play(SoundKind kind, float pitch = 1f, float delay = 0f);
    }
}
