using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 指の動きを、タップ・家具のドラッグ・視点の回転・拡大縮小に見分ける。
    /// 家具を動かしている間は、手のひらなどが触れても家具を放さないように、2 本目の指を無視する。
    /// </summary>
    public sealed class GestureReader
    {
        private readonly IGestureTarget target;
        private readonly float tapSlop;
        private State state = State.Idle;
        private int firstId;
        private int secondId;
        private bool isOnFurniture;
        private Vector2 startPosition;
        private Vector2 lastPosition;
        private FingerPair lastPair;

        /// <param name="target">見分けた操作を渡す相手。</param>
        /// <param name="tapSlop">タップとみなす、指のずれの上限（ピクセル）。</param>
        public GestureReader(IGestureTarget target, float tapSlop)
        {
            this.target = target;
            this.tapSlop = tapSlop;
        }

        private enum State
        {
            Idle,

            /// <summary>1 本目が触れて、まだタップかドラッグか決まらない。</summary>
            Pressing,
            DraggingFurniture,
            Orbiting,
            Pinching,

            /// <summary>操作が終わり、残りの指が離れるのを待つ。残った指で視点や家具が急に動くのを防ぐ。</summary>
            WaitingForRelease,
        }

        /// <summary>毎フレーム、画面に触れている指と、このフレームで離れた指をすべて渡す。</summary>
        public void Read(IReadOnlyList<Finger> fingers)
        {
            var touching = fingers.Where(finger => finger.Phase == FingerPhase.Touching).ToList();
            switch (state)
            {
                case State.DraggingFurniture:
                    DragFurniture(FindFirst(fingers), touching);
                    break;
                case State.Pinching:
                    ContinuePinch(touching);
                    break;
                default:
                    ReadOneFinger(fingers, touching);
                    break;
            }
        }

        /// <summary>今の操作をやめ、触れている指がすべて離れるまで何もしない。操作を渡す相手を切り替えるときに使う。</summary>
        public void WaitForRelease() => state = State.WaitingForRelease;

        private void ReadOneFinger(IReadOnlyList<Finger> fingers, List<Finger> touching)
        {
            if (touching.Count >= 2)
            {
                StartPinch(touching[0], touching[1]);
                return;
            }

            switch (state)
            {
                case State.Idle when touching.Count == 1:
                    Press(touching[0]);
                    break;
                case State.Pressing:
                    ContinuePress(FindFirst(fingers), touching);
                    break;
                case State.Orbiting:
                    Orbit(FindFirst(fingers), touching);
                    break;
                case State.WaitingForRelease:
                    Finish(touching);
                    break;
            }
        }

        private void Press(Finger finger)
        {
            firstId = finger.Id;
            startPosition = finger.Position;
            isOnFurniture = target.Press(finger.Position);
            state = State.Pressing;
        }

        private void ContinuePress(Finger first, List<Finger> touching)
        {
            var isMoved = Vector2.Distance(first.Position, startPosition) > tapSlop;
            if (first.Phase == FingerPhase.Touching)
            {
                if (!isMoved) return;

                lastPosition = first.Position;
                state = isOnFurniture ? State.DraggingFurniture : State.Orbiting;
                if (isOnFurniture) target.DragTo(first.Position);
                return;
            }

            if (first.Phase == FingerPhase.Lifted) Release(first.Position, isMoved);

            Finish(touching);
        }

        private void Release(Vector2 position, bool isMoved)
        {
            if (!isOnFurniture)
            {
                if (!isMoved) target.TapEmpty();
                return;
            }

            if (!isMoved)
            {
                target.Tap();
                return;
            }

            target.DragTo(position);
            target.Drop();
        }

        private void DragFurniture(Finger first, List<Finger> touching)
        {
            if (first.Phase == FingerPhase.Canceled)
            {
                target.CancelDrag();
                Finish(touching);
                return;
            }

            target.DragTo(first.Position);
            if (first.Phase == FingerPhase.Touching) return;

            target.Drop();
            Finish(touching);
        }

        private void Orbit(Finger first, List<Finger> touching)
        {
            if (first.Phase != FingerPhase.Touching)
            {
                Finish(touching);
                return;
            }

            target.Orbit(first.Position - lastPosition);
            lastPosition = first.Position;
        }

        private void StartPinch(Finger first, Finger second)
        {
            firstId = first.Id;
            secondId = second.Id;
            lastPair = new FingerPair(first.Position, second.Position);
            state = State.Pinching;
        }

        private void ContinuePinch(List<Finger> touching)
        {
            var pair = touching.Where(finger => finger.Id == firstId || finger.Id == secondId).OrderBy(finger => finger.Id == secondId).ToList();
            if (pair.Count < 2)
            {
                Finish(touching);
                return;
            }

            var next = new FingerPair(pair[0].Position, pair[1].Position);
            target.Pinch(lastPair, next);
            lastPair = next;
        }

        private void Finish(List<Finger> touching)
        {
            state = touching.Count == 0 ? State.Idle : State.WaitingForRelease;
        }

        /// <summary>1 本目の指。知らせが無いまま消えたときは、打ち切られたとみなす。</summary>
        private Finger FindFirst(IReadOnlyList<Finger> fingers)
        {
            foreach (var finger in fingers)
            {
                if (finger.Id == firstId) return finger;
            }

            return new Finger(firstId, lastPosition, FingerPhase.Canceled);
        }
    }
}
