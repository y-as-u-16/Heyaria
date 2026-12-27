using UnityEngine;

namespace Heyaria.View
{
    /// <summary><see cref="GestureReader"/> が見分けた操作を受け取る側。</summary>
    public interface IGestureTarget
    {
        /// <summary>1 本目の指が触れた。家具の上なら true を返し、Tap・DragTo・Drop・CancelDrag が続くのはそのときだけ。</summary>
        bool Press(Vector2 position);

        /// <summary>触れた家具を、動かさずに離した。</summary>
        void Tap();

        /// <summary>家具の無い所に触れて、動かさずに離した。</summary>
        void TapEmpty();

        void DragTo(Vector2 position);

        void Drop();

        /// <summary>家具を動かしている途中で、OS に操作を打ち切られた。</summary>
        void CancelDrag();

        void Orbit(Vector2 movement);

        void Pinch(FingerPair before, FingerPair after);
    }

    /// <summary>2 本の指の位置。</summary>
    public readonly struct FingerPair
    {
        public FingerPair(Vector2 first, Vector2 second)
        {
            First = first;
            Second = second;
        }

        public Vector2 First { get; }

        public Vector2 Second { get; }

        public Vector2 Center => (First + Second) / 2f;

        public float Span => Vector2.Distance(First, Second);
    }
}
