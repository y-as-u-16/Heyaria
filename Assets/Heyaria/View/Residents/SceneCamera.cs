using UnityEngine;

namespace Heyaria.View
{
    /// <summary>住む人を、上からの視点のまま、少し寄ってゆっくり追いかけるカメラ。</summary>
    internal sealed class SceneCamera
    {
        private const float Zoom = 1.45f;
        // 部屋のどこにいるかが分かるように、住む人を真ん中に置ききらない
        private const float FollowRatio = 0.6f;
        private const float FollowSpeed = 1.2f;
        private const float MoveSpeed = 2.2f;

        private readonly OrbitCamera whole;
        private Vector3 focus;

        /// <param name="now">今のカメラ。ここから動き始める。</param>
        /// <param name="whole">部屋全体が収まるカメラ。</param>
        public SceneCamera(OrbitCamera now, OrbitCamera whole)
        {
            this.whole = whole;
            focus = whole.Pivot;
            Position = now.Position;
            Rotation = now.Rotation;
        }

        public Vector3 Position { get; private set; }

        public Quaternion Rotation { get; private set; }

        /// <param name="spot">住む人がいる所。</param>
        /// <param name="deltaTime">前のフレームからの秒数。</param>
        public void Follow(Vector3 spot, float deltaTime)
        {
            var wanted = Vector3.Lerp(whole.Pivot, new Vector3(spot.x, 0f, spot.z), FollowRatio);
            focus = Vector3.Lerp(focus, wanted, 1f - Mathf.Exp(-FollowSpeed * deltaTime));
            var back = whole.Position - whole.Pivot;
            var move = 1f - Mathf.Exp(-MoveSpeed * deltaTime);
            Position = Vector3.Lerp(Position, focus + back / Zoom, move);
            Rotation = Quaternion.Slerp(Rotation, whole.Rotation, move);
        }
    }
}
