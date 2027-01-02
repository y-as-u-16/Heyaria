using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>住む人 1 人の体。正面は、家具と同じく手前（Z の負の向き）。使う間だけ、その場で組み立てる。</summary>
    internal sealed class ResidentBody : IDisposable
    {
        // 体の中の長さは、身長を 4 として書く
        private const float ModelHeight = 4f;
        private const float ThighLength = 0.9f;
        private const float ShinLength = 0.93f;
        private const float UpperArmLength = 0.57f;
        private const float ForearmLength = 0.5f;
        private const float ShadowHeight = 0.075f;
        private const float ShadowSize = 1.15f;
        private const float ShadowThickness = 0.001f;
        private const float HeadCenter = 0.36f;
        // 閉じた目も、細い線として残す
        private const float ClosedEye = 0.16f;
        private static readonly Vector3 EyeSize = new Vector3(0.024f, 0.032f, 0.014f);
        private static readonly Color EyeColor = new Color32(0x2B, 0x24, 0x22, 255);
        private static readonly Color ShoeColor = new Color32(0x6A, 0x51, 0x42, 255);

        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Material baseMaterial;
        private readonly Transform root;
        private readonly Transform shadow;
        private readonly Transform hips;
        private readonly Transform spine;
        private readonly Transform head;
        private readonly IReadOnlyList<Transform> eyes;
        private readonly Joint leftArm;
        private readonly Joint rightArm;
        private readonly Joint leftLeg;
        private readonly Joint rightLeg;

        /// <param name="look">見た目。</param>
        /// <param name="baseMaterial">色を替えて使うマテリアル。</param>
        /// <param name="cube">影の板。</param>
        /// <param name="shadowMaterial">足元の影。</param>
        /// <param name="parent">部屋。</param>
        public ResidentBody(ResidentLook look, Material baseMaterial, Mesh cube, Material shadowMaterial, Transform parent)
        {
            this.baseMaterial = baseMaterial;
            Scale = look.Height / ModelHeight;
            root = new GameObject("Resident").transform;
            root.SetParent(parent, false);
            shadow = CreateShadow(cube, shadowMaterial);
            var skin = Dye(look.Skin);
            var top = Dye(look.Top);
            var bottom = Dye(look.Bottom);
            var ball = Own(RoundShape.Ball());
            hips = Pivot("Hips", root, Vector3.up * ResidentPose.StandingHip);
            spine = Pivot("Spine", hips, Vector3.zero);
            AddTorso(top, skin);
            head = Pivot("Head", spine, new Vector3(0f, 1.18f, 0f));
            AddHead(look.Style, ball, skin, Dye(look.Hair));
            eyes = AddEyes(ball, Dye(EyeColor));
            (leftArm, rightArm) = (AddArm(-1f, top, skin), AddArm(1f, top, skin));
            var shoe = Dye(ShoeColor);
            (leftLeg, rightLeg) = (AddLeg(-1f, bottom, shoe), AddLeg(1f, bottom, shoe));
        }

        /// <summary>体の中の長さ 1 が、何マスか。</summary>
        public float Scale { get; }

        /// <param name="position">足元の位置。</param>
        /// <param name="rotation">体の向き。</param>
        /// <param name="pose">体の形。</param>
        /// <param name="size">大きさ。1 がふつう。</param>
        public void Show(Vector3 position, Quaternion rotation, ResidentPose pose, float size)
        {
            root.localPosition = position;
            root.localRotation = rotation;
            root.localScale = Vector3.one * (Scale * size);
            hips.localPosition = Vector3.up * pose.Hip;
            hips.localRotation = Quaternion.Euler(0f, pose.Twist, 0f);
            spine.localRotation = Quaternion.Euler(-pose.Lean, 0f, 0f);
            head.localRotation = Quaternion.Euler(-pose.Nod, 0f, 0f);
            foreach (var eye in eyes) eye.localScale = new Vector3(EyeSize.x, EyeSize.y * Mathf.Max(ClosedEye, pose.Eyes), EyeSize.z);
            leftArm.Bend(pose.LeftArm, -1f, 1f);
            rightArm.Bend(pose.RightArm, 1f, 1f);
            leftLeg.Bend(pose.LeftLeg, -1f, -1f);
            rightLeg.Bend(pose.RightLeg, 1f, -1f);
            // 寝ている間は、ベッドの上なので床に影を落とさない
            var isUpright = (rotation * Vector3.up).y > 0.9f;
            shadow.gameObject.SetActive(isUpright && size > 0f);
            shadow.localPosition = new Vector3(position.x, ShadowHeight, position.z);
        }

        public void Dispose()
        {
            SceneObjects.Destroy(root.gameObject);
            SceneObjects.Destroy(shadow.gameObject);
            foreach (var item in owned) SceneObjects.Destroy(item);
            owned.Clear();
        }

        private void AddTorso(Material cloth, Material skin)
        {
            var profile = new[]
            {
                new Vector2(0.02f, 0f), new Vector2(0.34f, 0f), new Vector2(0.4f, 0.05f), new Vector2(0.385f, 0.3f), new Vector2(0.37f, 0.6f), new Vector2(0.4f, 0.86f),
                new Vector2(0.39f, 0.98f), new Vector2(0.3f, 1.08f), new Vector2(0.16f, 1.14f), new Vector2(0.13f, 1.19f), new Vector2(0.1f, 1.19f),
            };
            AddPart(spine, Own(RoundShape.Turn(profile)), cloth, Vector3.down * 0.08f, new Vector3(1f, 1f, 0.7f));
            AddPart(spine, Own(RoundShape.Limb(0.24f, 0.1f, 0.1f)), skin, Vector3.up * 1.3f, Vector3.one);
        }

        private void AddHead(HairStyle style, Mesh ball, Material skin, Material hair)
        {
            var center = Vector3.up * HeadCenter;
            AddPart(head, ball, skin, center, new Vector3(0.29f, 0.32f, 0.29f));
            AddPart(head, ball, skin, center + new Vector3(0f, -0.1f, -0.285f), new Vector3(0.03f, 0.028f, 0.03f));
            AddPart(head, ball, hair, center + new Vector3(0f, 0.07f, 0.055f), new Vector3(0.325f, 0.325f, 0.31f), -14f);
            switch (style)
            {
                case HairStyle.Bob:
                    AddPart(head, ball, hair, center + new Vector3(0f, -0.1f, 0.1f), new Vector3(0.35f, 0.3f, 0.25f));
                    break;
                case HairStyle.Long:
                    AddPart(head, ball, hair, center + new Vector3(0f, -0.34f, 0.17f), new Vector3(0.3f, 0.56f, 0.16f));
                    break;
                case HairStyle.Bun:
                    AddPart(head, ball, hair, center + new Vector3(0f, 0.34f, 0.2f), Vector3.one * 0.14f);
                    break;
            }
        }

        private IReadOnlyList<Transform> AddEyes(Mesh ball, Material material)
        {
            return new[] { -1f, 1f }.Select(side => AddPart(head, ball, material, new Vector3(side * 0.1f, HeadCenter - 0.05f, -0.268f), EyeSize)).ToList();
        }

        private Joint AddArm(float side, Material cloth, Material skin)
        {
            var shoulder = Pivot("Arm", spine, new Vector3(side * 0.36f, 0.94f, 0f));
            AddPart(shoulder, Own(RoundShape.Limb(UpperArmLength, 0.155f, 0.125f)), cloth, Vector3.zero, Vector3.one);
            var elbow = Pivot("Elbow", shoulder, Vector3.down * UpperArmLength);
            AddPart(elbow, Own(RoundShape.Limb(ForearmLength * 0.8f, 0.125f, 0.105f)), cloth, Vector3.zero, Vector3.one);
            AddPart(elbow, Own(RoundShape.Limb(0.12f, 0.07f, 0.085f)), skin, Vector3.down * ForearmLength, Vector3.one);
            return new Joint(shoulder, elbow);
        }

        private Joint AddLeg(float side, Material cloth, Material shoe)
        {
            var thigh = Pivot("Leg", hips, new Vector3(side * 0.19f, -0.08f, 0f));
            AddPart(thigh, Own(RoundShape.Limb(ThighLength, 0.215f, 0.165f)), cloth, Vector3.zero, Vector3.one);
            var knee = Pivot("Knee", thigh, Vector3.down * ThighLength);
            AddPart(knee, Own(RoundShape.Limb(ShinLength - 0.1f, 0.165f, 0.13f)), cloth, Vector3.zero, Vector3.one);
            // 棒は下へ伸びるので、寝かせてつま先を前に向ける
            AddPart(knee, Own(RoundShape.Limb(0.3f, 0.125f, 0.115f)), shoe, new Vector3(0f, -ShinLength - 0.04f, 0.06f), Vector3.one, 90f);
            return new Joint(thigh, knee);
        }

        private Transform CreateShadow(Mesh cube, Material material)
        {
            var board = new GameObject("Resident Shadow", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            board.SetParent(root.parent, false);
            board.localScale = new Vector3(ShadowSize, ShadowThickness, ShadowSize);
            board.GetComponent<MeshFilter>().sharedMesh = cube;
            board.GetComponent<Renderer>().sharedMaterial = material;
            return board;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        private static Transform AddPart(Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 size, float pitch = 0f)
        {
            var part = new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            part.transform.localScale = size;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            // シーンの光は家具用のレイヤーだけを照らすので、既定のままでは光が当たらない
            renderer.renderingLayerMask = uint.MaxValue;
            return part.transform;
        }

        private Material Dye(Color color) => Own(new Material(baseMaterial) { color = color });

        private T Own<T>(T item) where T : UnityEngine.Object
        {
            owned.Add(item);
            return item;
        }

        /// <summary>腕か脚の、付け根と、ひじかひざ。</summary>
        private readonly struct Joint
        {
            private readonly Transform upper;
            private readonly Transform lower;

            public Joint(Transform upper, Transform lower)
            {
                this.upper = upper;
                this.lower = lower;
            }

            /// <param name="pose">曲げ方。</param>
            /// <param name="side">左が -1、右が 1。</param>
            /// <param name="forward">ひじは前へ曲がるので 1、ひざは後ろへ曲がるので -1。</param>
            public void Bend(LimbPose pose, float side, float forward)
            {
                upper.localRotation = Quaternion.Euler(pose.Swing, 0f, side * pose.Spread);
                lower.localRotation = Quaternion.Euler(forward * pose.Bend, 0f, 0f);
            }
        }
    }
}
