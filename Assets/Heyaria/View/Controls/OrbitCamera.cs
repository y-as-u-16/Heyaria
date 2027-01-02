using UnityEngine;

namespace Heyaria.View
{
    /// <summary>部屋のまわりを回るカメラの位置と向き。動かすと新しい値を返す。</summary>
    public sealed class OrbitCamera
    {
        public const float FieldOfView = 45f;

        // 下げすぎると、画面の上の端が床に当たらなくなり、家具で部屋の奥が見えなくなる
        public const float MinPitch = 35f;
        public const float MaxPitch = 89f;
        public const float MinZoom = 0.8f;
        public const float MaxZoom = 5f;

        // これより近いと、低い角度のときにカメラが背の高い家具の中に入る
        private const float MinDistance = 6f;
        private const float StartPitch = 58f;
        private const float FitMargin = 1.05f;
        private const float DegreesPerScreen = 180f;
        private const float MinFingerSpan = 1f;

        private readonly Bounds room;
        private readonly Vector2 screen;
        private readonly Rect area;
        private readonly Vector3 pivot;
        private readonly float yaw;
        private readonly float pitch;
        private readonly float zoom;

        /// <summary>部屋全体が画面に収まる位置から始める。</summary>
        public OrbitCamera(Bounds room, Vector2 screen)
            : this(room, screen, new Rect(Vector2.zero, screen), new Vector3(room.center.x, 0f, room.center.z), 0f, StartPitch, 1f)
        {
        }

        private OrbitCamera(Bounds room, Vector2 screen, Rect area, Vector3 pivot, float yaw, float pitch, float zoom)
        {
            this.room = room;
            this.screen = screen;
            this.area = area;
            this.pivot = pivot;
            this.yaw = Mathf.Repeat(yaw, 360f);
            this.pitch = Mathf.Clamp(pitch, MinPitch, MaxPitch);
            var slopes = PhotoFraming.SlopesOf(area, screen, FieldOfView);
            var fitDistance = FitDistance(slopes);
            this.zoom = Mathf.Clamp(zoom, MinZoom, Mathf.Min(MaxZoom, fitDistance / MinDistance));
            Rotation = Quaternion.Euler(this.pitch, this.yaw, 0f);
            Position = pivot - Rotation * new Vector3(slopes.center.x, slopes.center.y, 1f) * (fitDistance / this.zoom);
        }

        public Vector3 Position { get; }

        /// <summary>部屋を見せる範囲の中央に見えている床の点。</summary>
        public Vector3 Pivot => pivot;

        public Quaternion Rotation { get; }

        /// <summary>別の部屋の全体が、同じ範囲に収まる位置から始め直す。</summary>
        public OrbitCamera Facing(Bounds newRoom)
        {
            return new OrbitCamera(newRoom, screen, area, new Vector3(newRoom.center.x, 0f, newRoom.center.z), 0f, StartPitch, 1f);
        }

        /// <param name="newScreen">画面の大きさ。</param>
        /// <param name="newArea">画面のうち、部屋を見せる範囲。左下が (0, 0)。</param>
        public OrbitCamera Resized(Vector2 newScreen, Rect newArea) => new OrbitCamera(room, newScreen, newArea, pivot, yaw, pitch, zoom);

        /// <summary>指の動きに部屋がついてくる向きに回す。</summary>
        public OrbitCamera Orbited(Vector2 movement)
        {
            var degrees = movement * (DegreesPerScreen / Mathf.Min(screen.x, screen.y));
            return new OrbitCamera(room, screen, area, pivot, yaw + degrees.x, pitch - degrees.y, zoom);
        }

        /// <summary>2 本の指の開き具合で拡大し、指の間にあった床が指の間に残るように中心をずらす。</summary>
        public OrbitCamera Pinched(FingerPair before, FingerPair after)
        {
            var ratio = Mathf.Max(after.Span, MinFingerSpan) / Mathf.Max(before.Span, MinFingerSpan);
            var zoomed = new OrbitCamera(room, screen, area, pivot, yaw, pitch, zoom * ratio);
            if (!TryHitFloor(before.Center, 0f, out var from) || !zoomed.TryHitFloor(after.Center, 0f, out var to)) return zoomed;

            var moved = pivot + from - to;
            var insideRoom = new Vector3(Mathf.Clamp(moved.x, room.min.x, room.max.x), 0f, Mathf.Clamp(moved.z, room.min.z, room.max.z));
            return new OrbitCamera(room, screen, area, insideRoom, yaw, pitch, zoomed.zoom);
        }

        /// <summary>画面のその場所から、奥へまっすぐ伸びる線。</summary>
        public Ray RayAt(Vector2 position) => ScreenRay.At(position, screen, FieldOfView, Position, Rotation);

        /// <summary>画面のその場所に見えている、床から <paramref name="height"/> の高さの点。</summary>
        public bool TryHitFloor(Vector2 position, float height, out Vector3 point)
        {
            var ray = RayAt(position);
            var isHit = new Plane(Vector3.up, new Vector3(0f, height, 0f)).Raycast(ray, out var distance);
            point = isHit ? ray.GetPoint(distance) : Vector3.zero;
            return isHit;
        }

        /// <summary>その点が、部屋を見せる範囲の中に映るか。手前の物に隠れているかは調べない。</summary>
        public bool Shows(Vector3 point)
        {
            var local = Quaternion.Inverse(Rotation) * (point - Position);
            return local.z > 0f && PhotoFraming.SlopesOf(area, screen, FieldOfView).Contains(new Vector2(local.x, local.y) / local.z);
        }

        /// <summary>始めの向きで、部屋の 8 つの角がすべて見せる範囲に入る距離。小さい部屋でも <see cref="MinDistance"/> より近づかない。</summary>
        private float FitDistance(Rect slopes)
        {
            var half = slopes.size / 2f;
            var toCamera = Quaternion.Inverse(Quaternion.Euler(StartPitch, 0f, 0f));
            var distance = 0f;
            for (var corner = 0; corner < 8; corner++)
            {
                var side = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                var point = toCamera * Vector3.Scale(room.extents, side);
                distance = Mathf.Max(distance, (point.x - slopes.xMax * point.z) / half.x, (slopes.xMin * point.z - point.x) / half.x);
                distance = Mathf.Max(distance, (point.y - slopes.yMax * point.z) / half.y, (slopes.yMin * point.z - point.y) / half.y);
            }

            return Mathf.Max(distance * FitMargin, MinDistance);
        }
    }
}
