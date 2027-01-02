using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>顔の側から寄って見る所。</summary>
    internal readonly struct CloseUp
    {
        public CloseUp(Vector3 middle, float yaw)
        {
            Middle = middle;
            Yaw = yaw;
        }

        /// <summary>住む人の体の真ん中。</summary>
        public Vector3 Middle { get; }

        /// <summary>カメラの左右の向き（度）。</summary>
        public float Yaw { get; }
    }

    /// <summary>住む人を、上からの視点のまま、少し寄ってゆっくり追いかけ、最後は顔の側へ回るカメラ。</summary>
    internal sealed class SceneCamera
    {
        private const float MostZoom = 1.45f;
        // 寝ている人の頭まで入るように、体の真ん中からこれだけ広く見せる
        private const float Margin = 2f;
        // 部屋のどこにいるかが分かるように、住む人を真ん中に置ききらない
        private const float FollowRatio = 0.6f;
        private const float FollowSpeed = 1.6f;
        private const float MoveSpeed = 2.2f;

        private const float FaceZoom = 2.7f;
        // 眠っている人の顔も、座っている人の顔も見える高さ
        private const float FacePitch = 42f;
        private const float TurnSpeed = 1.8f;

        private readonly float halfWidth;
        private Vector3 focus;
        private Vector2 angles;

        /// <param name="now">今のカメラ。ここから動き始める。</param>
        /// <param name="roomWidth">間取りの横のマス数。</param>
        public SceneCamera(OrbitCamera now, int roomWidth)
        {
            halfWidth = roomWidth / 2f;
            focus = now.Pivot;
            angles = now.Rotation.eulerAngles;
            Position = now.Position;
            Rotation = now.Rotation;
        }

        public Vector3 Position { get; private set; }

        public Quaternion Rotation { get; private set; }

        /// <param name="spots">住む人の体の真ん中。1 つ以上。</param>
        /// <param name="whole">部屋全体が収まるカメラ。画面を回すと変わる。</param>
        /// <param name="face">顔の側から寄って見る所。上から見るなら null。</param>
        /// <param name="deltaTime">前のフレームからの秒数。</param>
        public void Follow(IReadOnlyList<Vector3> spots, OrbitCamera whole, CloseUp? face, float deltaTime)
        {
            var center = spots.Aggregate(Vector3.zero, (sum, spot) => sum + spot) / spots.Count;
            var overview = Vector3.Lerp(whole.Pivot, new Vector3(center.x, 0f, center.z), FollowRatio);
            var farthest = spots.Max(spot => Vector3.Distance(new Vector3(spot.x, 0f, spot.z), overview));
            var zoom = face == null ? Mathf.Clamp(halfWidth / (farthest + Margin), 1f, MostZoom) : FaceZoom;
            var wholeAngles = whole.Rotation.eulerAngles;
            var turn = 1f - Mathf.Exp(-TurnSpeed * deltaTime);
            angles = new Vector2(Mathf.LerpAngle(angles.x, face == null ? wholeAngles.x : FacePitch, turn), Mathf.LerpAngle(angles.y, face?.Yaw ?? wholeAngles.y, turn));
            focus = Vector3.Lerp(focus, face?.Middle ?? overview, 1f - Mathf.Exp(-FollowSpeed * deltaTime));
            var wanted = Quaternion.Euler(angles.x, angles.y, 0f);
            var distance = Vector3.Distance(whole.Position, whole.Pivot) / zoom;
            var move = 1f - Mathf.Exp(-MoveSpeed * deltaTime);
            Position = Vector3.Lerp(Position, focus + wanted * Vector3.back * distance, move);
            Rotation = Quaternion.Slerp(Rotation, wanted, move);
        }
    }
}
