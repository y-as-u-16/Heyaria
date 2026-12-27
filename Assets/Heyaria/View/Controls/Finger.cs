using UnityEngine;

namespace Heyaria.View
{
    public enum FingerPhase
    {
        Touching,
        Lifted,

        /// <summary>電話や通知などで、OS がタッチを取り上げた。</summary>
        Canceled,
    }

    /// <summary>あるフレームでの指 1 本。位置は画面の左下が (0, 0) のピクセル。</summary>
    public readonly struct Finger
    {
        public Finger(int id, Vector2 position, FingerPhase phase = FingerPhase.Touching)
        {
            Id = id;
            Position = position;
            Phase = phase;
        }

        public int Id { get; }

        public Vector2 Position { get; }

        public FingerPhase Phase { get; }
    }
}
