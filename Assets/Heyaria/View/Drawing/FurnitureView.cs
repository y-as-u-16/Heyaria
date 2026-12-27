using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>家具 1 つの箱。配置はマスごとに変わるので、見た目はなめらかに追いかける。</summary>
    internal sealed class FurnitureView
    {
        // 隣り合う家具の境目が見えるように、マスより少し小さく描く
        private const float Gap = 0.05f;
        private const float FrontWidthRatio = 0.6f;
        private const float FrontThickness = 0.22f;
        private const float FrontRise = 0.04f;
        private const float LiftHeight = 0.35f;
        private const float FollowSpeed = 22f;
        private const float ShakeSeconds = 0.35f;
        private const float ShakeDegrees = 7f;
        private const float ShakeCount = 3f;

        private readonly BlockFactory blocks;
        private readonly Transform root;
        private readonly Renderer body;
        private readonly Color color;
        private Quaternion facing;
        private float shakeLeft;

        public FurnitureView(PlacedFurniture item, Color color, BlockFactory blocks, Transform parent)
        {
            this.blocks = blocks;
            this.color = color;
            root = new GameObject(item.Id).transform;
            root.SetParent(parent, false);
            root.localPosition = BoardSpace.CenterOf(item.Footprint);
            facing = BoardSpace.ToWorld(item.Rotation);
            root.localRotation = facing;

            var size = new Vector3(item.Furniture.Width - Gap * 2f, FurnitureShape.HeightOf(item.Furniture), item.Furniture.Depth - Gap * 2f);
            body = blocks.Create("Body", root, new Bounds(Vector3.up * (size.y / 2f), size), color);
            blocks.Create("Front", root, FrontBounds(size), BlockColors.FurnitureFront);
        }

        public void ShowProblem(bool hasProblem) => blocks.Paint(body, hasProblem ? BlockColors.Problem : color);

        /// <summary>回せなかったことを、小さく首を振って知らせる。</summary>
        public void Shake() => shakeLeft = ShakeSeconds;

        public void Follow(PlacedFurniture item, bool isLifted, float deltaTime)
        {
            var follow = 1f - Mathf.Exp(-FollowSpeed * deltaTime);
            var wanted = BoardSpace.CenterOf(item.Footprint) + Vector3.up * (isLifted ? LiftHeight : 0f);
            root.localPosition = Vector3.Lerp(root.localPosition, wanted, follow);
            facing = Quaternion.Slerp(facing, BoardSpace.ToWorld(item.Rotation), follow);
            shakeLeft = Mathf.Max(0f, shakeLeft - deltaTime);
            root.localRotation = facing * Quaternion.Euler(0f, ShakeAngle(), 0f);
        }

        private float ShakeAngle()
        {
            var remaining = shakeLeft / ShakeSeconds;
            return Mathf.Sin((1f - remaining) * ShakeCount * 2f * Mathf.PI) * ShakeDegrees * remaining;
        }

        /// <summary>上からも前からも見えるように、正面の縁を上から下まで覆う帯。</summary>
        private static Bounds FrontBounds(Vector3 body)
        {
            var size = new Vector3(body.x * FrontWidthRatio, body.y + FrontRise, FrontThickness);
            return new Bounds(new Vector3(0f, size.y / 2f, -(body.z - FrontThickness) / 2f - FrontRise), size);
        }
    }
}
