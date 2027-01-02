using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>住む人を、上からの視点のまま、少し寄ってゆっくり追いかけるカメラ。</summary>
    internal sealed class SceneCamera
    {
        private const float MostZoom = 1.45f;
        // 寝ている人の頭まで入るように、体の真ん中からこれだけ広く見せる
        private const float Margin = 2f;
        // 部屋のどこにいるかが分かるように、住む人を真ん中に置ききらない
        private const float FollowRatio = 0.6f;
        private const float FollowSpeed = 1.2f;
        private const float MoveSpeed = 2.2f;

        private readonly float halfWidth;
        private Vector3 focus;

        /// <param name="now">今のカメラ。ここから動き始める。</param>
        /// <param name="roomWidth">間取りの横のマス数。</param>
        public SceneCamera(OrbitCamera now, int roomWidth)
        {
            halfWidth = roomWidth / 2f;
            focus = now.Pivot;
            Position = now.Position;
            Rotation = now.Rotation;
        }

        public Vector3 Position { get; private set; }

        public Quaternion Rotation { get; private set; }

        /// <param name="spots">住む人の体の真ん中。1 つ以上。</param>
        /// <param name="whole">部屋全体が収まるカメラ。画面を回すと変わる。</param>
        /// <param name="deltaTime">前のフレームからの秒数。</param>
        public void Follow(IReadOnlyList<Vector3> spots, OrbitCamera whole, float deltaTime)
        {
            var center = spots.Aggregate(Vector3.zero, (sum, spot) => sum + spot) / spots.Count;
            var wanted = Vector3.Lerp(whole.Pivot, new Vector3(center.x, 0f, center.z), FollowRatio);
            var farthest = spots.Max(spot => Vector3.Distance(new Vector3(spot.x, 0f, spot.z), wanted));
            var zoom = Mathf.Clamp(halfWidth / (farthest + Margin), 1f, MostZoom);
            focus = Vector3.Lerp(focus, wanted, 1f - Mathf.Exp(-FollowSpeed * deltaTime));
            var back = whole.Position - whole.Pivot;
            var move = 1f - Mathf.Exp(-MoveSpeed * deltaTime);
            Position = Vector3.Lerp(Position, focus + back / zoom, move);
            Rotation = Quaternion.Slerp(Rotation, whole.Rotation, move);
        }
    }
}
