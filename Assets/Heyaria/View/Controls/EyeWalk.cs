using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 人の目線で、飾った部屋の中を見て歩く。なぞると見回し、床をタップするとそこへ歩く。家具は動かさない。
    /// 歩いている間も向きは変えない。勝手に向きが変わると酔いやすい。
    /// </summary>
    public sealed class EyeWalk : IGestureTarget
    {
        private const float MaxSpeed = 4f;
        private const float Acceleration = 8f;

        // 0 まで落とすと、着く直前でいつまでも止まらない
        private const float MinSpeed = 0.3f;
        private const float WallHeight = 4f;
        private const int StartDirections = 16;

        // 目の高さより背の高い家具は、すぐ前まで寄ると画面がその面だけになる
        private const float TallFurnitureGap = 2.5f;
        private const float StepBack = 0.1f;

        private readonly RoomLayout layout;
        private readonly Strolling strolling;
        private readonly List<Bounds> walls;
        private readonly Queue<Vector2> path = new Queue<Vector2>();
        private Vector2 pressed;
        private float speed;

        private EyeWalk(RoomLayout layout, Strolling strolling, EyeCamera camera)
        {
            this.layout = layout;
            this.strolling = strolling;
            walls = MapBlocks.Split(layout.Room.Map).Where(block => block.Kind == CellKind.Wall).Select(block => BoardSpace.BoundsOf(block.Cells, WallHeight)).ToList();
            Camera = camera;
        }

        public EyeCamera Camera { get; private set; }

        public bool IsWalking => path.Count > 0;

        /// <summary>部屋に入る。床がすべてふさがっていて、どこにも立てなければ false。</summary>
        /// <param name="layout">飾った部屋。</param>
        /// <param name="screen">画面の大きさ。</param>
        /// <param name="last">前に見ていた場所と向き。初めてなら null で、入口に立つ。</param>
        /// <param name="walk">入ったあとの状態。</param>
        public static bool TryEnter(RoomLayout layout, Vector2 screen, EyeCamera last, out EyeWalk walk)
        {
            walk = null;
            var strolling = new Strolling(layout);
            if (last != null && StrollPath.IsClear(strolling, last.Spot, last.Spot))
            {
                walk = new EyeWalk(layout, strolling, last.Resized(screen));
                return true;
            }

            var wanted = last?.Spot ?? StrollPath.CenterOf(layout.Room.Entrance);
            if (!strolling.TryFindStand(wanted.x, wanted.y, out var cell)) return false;

            var spot = StrollPath.CenterOf(cell);
            walk = new EyeWalk(layout, strolling, last?.Resized(screen).MovedTo(spot) ?? new EyeCamera(spot, FindOpenYaw(layout.Room.Map, spot), screen));
            return true;
        }

        public void Resize(Vector2 screen) => Camera = Camera.Resized(screen);

        public void Advance(float deltaTime)
        {
            if (!IsWalking) return;

            // 着くときに、ちょうど止まれる速さまで落とす
            var braking = Mathf.Sqrt(2f * Acceleration * Remaining());
            speed = Mathf.Max(MinSpeed, Mathf.Min(speed + Acceleration * deltaTime, MaxSpeed, braking));
            var left = speed * deltaTime;
            var spot = Camera.Spot;
            while (IsWalking && left > 0f)
            {
                var before = spot;
                spot = Vector2.MoveTowards(spot, path.Peek(), left);
                left -= Vector2.Distance(before, spot);
                if (spot == path.Peek()) path.Dequeue();
                else break;
            }

            Camera = Camera.MovedTo(spot);
            if (!IsWalking) speed = 0f;
        }

        /// <summary>家具は動かさないので、家具の上でも家具に触れたことにしない。</summary>
        public bool Press(Vector2 position)
        {
            pressed = position;
            return false;
        }

        public void TapEmpty()
        {
            if (!TryFindTarget(Camera.RayAt(pressed), out var target)) return;

            path.Clear();
            foreach (var point in StrollPath.Find(strolling, Camera.Spot, target)) path.Enqueue(point);
            if (!IsWalking) speed = 0f;
        }

        public void Orbit(Vector2 movement) => Camera = Camera.Looked(movement);

        public void Tap()
        {
        }

        public void DragTo(Vector2 position)
        {
        }

        public void Drop()
        {
        }

        public void CancelDrag()
        {
        }

        public void Pinch(FingerPair before, FingerPair after)
        {
        }

        /// <summary>タップした所に見えている床か、家具の表面。背の高い家具なら、その少し手前。壁・天井・玄関のドアなら false。</summary>
        private bool TryFindTarget(Ray ray, out Vector2 target)
        {
            target = default;
            var furniture = FurnitureShape.FindHit(layout.Placements, ray, out var point);
            if (furniture == null && !TryHitFloor(ray, out point)) return false;

            // 壁の前まで歩くと、画面が壁だけになって、どこにいるか分からなくなる
            var distance = Vector3.Distance(ray.origin, point);
            if (walls.Any(wall => wall.IntersectRay(ray, out var toWall) && toWall < distance)) return false;

            target = BoardSpace.ToCells(point);
            return furniture == null || FurnitureShape.HeightOf(furniture.Furniture) <= EyeCamera.Height || TryStepBack(ref target);
        }

        /// <summary>行き先を、今いる場所のほうへ、立てる所まで戻す。戻しきれないほど近くにいれば false。</summary>
        private bool TryStepBack(ref Vector2 target)
        {
            var surface = target;
            var away = Vector2.Distance(surface, Camera.Spot);
            for (var gap = TallFurnitureGap; gap < away; gap += StepBack)
            {
                target = Vector2.MoveTowards(surface, Camera.Spot, gap);
                if (strolling.CanStandAt(new GridPoint(Mathf.FloorToInt(target.x), Mathf.FloorToInt(target.y)))) return true;
            }

            return false;
        }

        /// <summary>部屋の床に当たるか。玄関の口の先には床が無く、ドアが見えている。</summary>
        private bool TryHitFloor(Ray ray, out Vector3 point)
        {
            var isHit = new Plane(Vector3.up, 0f).Raycast(ray, out var distance);
            point = ray.GetPoint(distance);
            return isHit && layout.Room.Map.IsFloorAt(BoardSpace.ToCell(point));
        }

        private float Remaining()
        {
            var total = 0f;
            var from = Camera.Spot;
            foreach (var point in path)
            {
                total += Vector2.Distance(from, point);
                from = point;
            }

            return total;
        }

        /// <summary>壁までいちばん遠くまで見通せる向き。入ってすぐ、目の前が壁にならないようにする。</summary>
        private static float FindOpenYaw(RoomMap map, Vector2 spot)
        {
            const float step = 0.25f;
            float Reach(float yaw)
            {
                var direction = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), -Mathf.Cos(yaw * Mathf.Deg2Rad));
                var distance = 0f;
                while (map.IsFloorAt(new GridPoint(Mathf.FloorToInt(spot.x + direction.x * distance), Mathf.FloorToInt(spot.y + direction.y * distance)))) distance += step;
                return distance;
            }

            return Enumerable.Range(0, StartDirections).Select(index => index * 360f / StartDirections).OrderByDescending(Reach).First();
        }
    }
}
