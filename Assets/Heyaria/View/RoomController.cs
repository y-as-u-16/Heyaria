using System;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 操作に合わせて、部屋の配置と視点を変える。
    /// 重なる場所で指を離しても、家具は赤いままそこに残す。勝手に戻さず、好きなときに置き直してもらう。
    /// </summary>
    public sealed class RoomController : IGestureTarget
    {
        private FurnitureDrag drag;
        private RoomLayout layoutAtPress;
        private RoomProblems problemsAtPress;

        public RoomController(RoomLayout layout, Vector2 screen)
        {
            var map = layout.Room.Map;
            Layout = layout;
            Problems = new RoomProblems(layout);
            Camera = new OrbitCamera(BoardSpace.BoundsOf(new CellRect(new GridPoint(0, 0), map.Width, map.Depth), 0f), screen);
        }

        /// <summary>回せる場所が近くに無く、家具を回さなかった。引数は配置 ID。</summary>
        public event Action<string> TurnRefused;

        public RoomLayout Layout { get; private set; }

        public RoomProblems Problems { get; private set; }

        public OrbitCamera Camera { get; private set; }

        /// <summary>動かしている家具の配置 ID。動かしていなければ null。</summary>
        public string DraggedId { get; private set; }

        public void Resize(Vector2 screen) => Camera = Camera.Resized(screen);

        public bool Press(Vector2 position)
        {
            var item = FurnitureShape.FindHit(Layout.Placements, Camera.RayAt(position), out var point);
            layoutAtPress = Layout;
            problemsAtPress = Problems;
            drag = item == null ? null : new FurnitureDrag(item, point, Layout.Room.Map);
            return item != null;
        }

        public void Tap()
        {
            if (PlacementRules.TryTurnNearby(Layout, drag.Id, TurnDirection.Clockwise, out var turned))
            {
                Apply(turned, drag.Id);
            }
            else
            {
                TurnRefused?.Invoke(drag.Id);
            }
        }

        public void DragTo(Vector2 position)
        {
            DraggedId = drag.Id;
            if (!Camera.TryHitFloor(position, drag.GrabbedHeight, out var point)) return;

            var before = drag.Position;
            drag.MoveTo(point);
            if (!drag.Position.Equals(before)) Apply(Layout.Move(drag.Id, drag.Position), drag.Id);
        }

        public void Drop() => DraggedId = null;

        public void CancelDrag()
        {
            DraggedId = null;
            Layout = layoutAtPress;
            Problems = problemsAtPress;
        }

        public void Orbit(Vector2 movement) => Camera = Camera.Orbited(movement);

        public void Pinch(FingerPair before, FingerPair after) => Camera = Camera.Pinched(before, after);

        private void Apply(RoomLayout layout, string movedId)
        {
            Layout = layout;
            Problems = new RoomProblems(layout, movedId);
        }
    }
}
