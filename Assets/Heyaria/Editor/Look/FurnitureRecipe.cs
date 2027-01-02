using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>
    /// 家具 1 つの形とマテリアル。単位はマス（約 40 cm）で、原点は床の中央、正面は Z の負の向き。
    /// 大きさは furniture.json のマス数から隣との隙間を引いたもの、高さは FurnitureShape に合わせる。
    /// </summary>
    internal sealed class FurnitureRecipe
    {
        private readonly MeshDraft draft = new MeshDraft();

        public FurnitureRecipe(string furnitureId, float shadowStrength, params LookMaterial[] materials)
        {
            FurnitureId = furnitureId;
            ShadowStrength = shadowStrength;
            Materials = materials;
        }

        public string FurnitureId { get; }

        public float ShadowStrength { get; }

        /// <summary>先頭が、色替えで変える部分。</summary>
        public IReadOnlyList<LookMaterial> Materials { get; }

        public Mesh ToMesh() => draft.ToMesh(FurnitureId);

        public void Legs(int slot, float width, float depth, float height, float thickness)
        {
            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -1f, 1f })
                {
                    var inset = new Vector3(x * (width - thickness) / 2f, height / 2f, z * (depth - thickness) / 2f);
                    Box(slot, inset, new Vector3(thickness, height, thickness), 0.03f);
                }
            }
        }

        public void Lathe(int slot, params (float Radius, float Height)[] profile) => Lathe(slot, Vector3.zero, profile);

        /// <param name="slot">マテリアルの番号。</param>
        /// <param name="foot">軸の足元の位置。</param>
        /// <param name="profile">断面。軸からの距離と高さを、下から上へ渡す。</param>
        public void Lathe(int slot, Vector3 foot, params (float Radius, float Height)[] profile) => AddLathe(slot, foot, profile, LatheShape.DefaultSides);

        /// <summary>手前を向いた丸い部品。</summary>
        /// <param name="slot">マテリアルの番号。</param>
        /// <param name="center">奥の面の中心。</param>
        /// <param name="sides">一周の分け方。</param>
        /// <param name="profile">断面。軸からの距離と手前への出方を、奥から手前へ渡す。</param>
        public void Dial(int slot, Vector3 center, int sides, params (float Radius, float Height)[] profile) => AddLathe(slot, center, profile, sides, -90f);

        /// <summary>断面の点どうしのつなぎ目に段が見えない、なめらかな削り出し。</summary>
        /// <inheritdoc cref="Lathe(int, Vector3, (float, float)[])"/>
        public void SmoothLathe(int slot, Vector3 foot, params (float Radius, float Height)[] profile) => SmoothLathe(slot, foot, LatheShape.DefaultSides, profile);

        /// <param name="slot">マテリアルの番号。</param>
        /// <param name="foot">軸の足元の位置。</param>
        /// <param name="sides">一周の分け方。細い柱は少なくてよい。</param>
        /// <param name="profile">断面。軸からの距離と高さを、下から上へ渡す。</param>
        public void SmoothLathe(int slot, Vector3 foot, int sides, params (float Radius, float Height)[] profile)
        {
            var first = draft.VertexCount;
            AddLathe(slot, foot, profile, sides);
            draft.SmoothNormals(first);
        }

        /// <summary>葉脈の模様を 1 枚に 1 つ貼る葉。</summary>
        public void BroadLeaf(int slot, float height, float direction, float reach, float rise, float width)
        {
            new BroadLeafShape(Vector3.up * height, direction, reach, rise, width).AddTo(draft, slot);
        }

        /// <summary>角の丸みが見えない、細かい部品。</summary>
        public void FlatBox(int slot, Vector3 center, Vector3 size) => draft.AddFlatBox(center, size, Materials[slot].Pattern.Size, slot);

        /// <summary>既製の形と同じ画像を貼る箱。ずらす量で、画像の中の板 1 枚分に収める。</summary>
        public void FlatBox(int slot, Vector3 center, Vector3 size, float patternSize, Vector2 patternOffset)
        {
            draft.AddFlatBox(center, size, patternSize, slot, patternOffset);
        }

        public void Box(int slot, Vector3 center, Vector3 size, float radius, float puff = 0f, float tilt = 0f, float wrinkle = 0f, int leastSteps = RoundedBox.DefaultLeastSteps)
        {
            new RoundedBox(center, size, radius, puff, tilt, wrinkle, leastSteps).AddTo(draft, slot, Materials[slot].Pattern.Size);
        }

        /// <summary>台に掛けて、縁から垂らした布。</summary>
        public void Drape(int slot, DrapedCloth cloth) => cloth.AddTo(draft, slot, Materials[slot].Pattern.Size);

        /// <summary>縁に縫い目のひもが付いた、ふくらんだクッション。傾きを -90 度に近づけると、背もたれのように立つ。</summary>
        /// <param name="slot">クッションのマテリアルの番号。</param>
        /// <param name="center">クッションの中心。</param>
        /// <param name="size">クッションの大きさ。</param>
        /// <param name="radius">クッションの角の丸み。</param>
        /// <param name="puff">上下の面の中央をふくらませる高さ。</param>
        /// <param name="tilt">X 軸まわりの傾き（度）。</param>
        /// <param name="wrinkle">布のしわの高さ。</param>
        /// <param name="pipingSlot">ひものマテリアルの番号。省くと、クッションと同じにする。</param>
        /// <param name="leastSteps">面を最低いくつに分けるか。<see cref="RoundedBox"/> と同じ。</param>
        public void PipedCushion(int slot, Vector3 center, Vector3 size, float radius, float puff, float tilt = 0f, float wrinkle = 0f, int? pipingSlot = null, int leastSteps = RoundedBox.DefaultLeastSteps)
        {
            Box(slot, center, size, radius, puff, tilt, wrinkle, leastSteps);
            new CushionPiping(center, size, radius, tilt).AddTo(draft, pipingSlot ?? slot, Materials[pipingSlot ?? slot].Pattern.Size);
        }

        /// <summary>床に置いた薄い布。少しずつ高くして重ねると、縁取りになる。</summary>
        public void Tier(int slot, float width, float depth, float height)
        {
            Box(slot, new Vector3(0f, height / 2f, 0f), new Vector3(width, height, depth), 0.02f);
        }

        /// <summary>既製の形を、決めた大きさに縮めて使う。</summary>
        /// <param name="name">形のファイルの名前。</param>
        /// <param name="size">仕上がりの幅・高さ・奥行き。</param>
        /// <param name="parts">ファイルの中の部分の名前。この家具のマテリアルの順に並べる。</param>
        public void Model(string name, Vector3 size, params string[] parts)
        {
            new ReadyMadeShape(parts.Select(part => LookAssets.LoadModel(name, part)).ToList(), size).AddTo(draft);
        }

        private void AddLathe(int slot, Vector3 foot, IEnumerable<(float Radius, float Height)> profile, int sides, float tilt = 0f)
        {
            LatheShape.AddTo(draft, slot, Materials[slot].Pattern.Size, foot, profile.Select(point => new Vector2(point.Radius, point.Height)).ToList(), sides, tilt);
        }
    }
}
