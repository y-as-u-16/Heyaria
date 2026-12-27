using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>家具 1 つの動き。配置はマスごとに変わるので、見た目はなめらかに追いかける。</summary>
    internal sealed class FurnitureView
    {
        private const float LiftHeight = 0.35f;
        private const float FollowSpeed = 22f;
        private const float ShakeSeconds = 0.35f;
        private const float ShakeDegrees = 7f;
        private const float ShakeCount = 3f;

        private readonly Transform root;
        private readonly FurnitureBody body;
        private Quaternion facing;
        private float shakeLeft;

        public FurnitureView(PlacedFurniture item, Color boxColor, FurnitureBuilder builder, Transform parent)
        {
            root = new GameObject(item.Id).transform;
            root.SetParent(parent, false);
            root.localPosition = BoardSpace.CenterOf(item.Footprint);
            facing = BoardSpace.ToWorld(item.Rotation);
            root.localRotation = facing;
            body = builder.Build(item.Furniture, boxColor, root);
        }

        public void ShowProblem(bool hasProblem) => body.ShowProblem(hasProblem);

        /// <summary>回せなかったことを、小さく首を振って知らせる。</summary>
        public void Shake() => shakeLeft = ShakeSeconds;

        public void Follow(PlacedFurniture item, bool isLifted, float deltaTime)
        {
            var follow = 1f - Mathf.Exp(-FollowSpeed * deltaTime);
            var wanted = BoardSpace.CenterOf(item.Footprint) + Vector3.up * (isLifted ? LiftHeight : 0f);
            root.localPosition = Vector3.Lerp(root.localPosition, wanted, follow);
            body.KeepShadowOnFloor(root.localPosition.y);
            facing = Quaternion.Slerp(facing, BoardSpace.ToWorld(item.Rotation), follow);
            shakeLeft = Mathf.Max(0f, shakeLeft - deltaTime);
            root.localRotation = facing * Quaternion.Euler(0f, ShakeAngle(), 0f);
        }

        private float ShakeAngle()
        {
            var remaining = shakeLeft / ShakeSeconds;
            return Mathf.Sin((1f - remaining) * ShakeCount * 2f * Mathf.PI) * ShakeDegrees * remaining;
        }
    }
}
