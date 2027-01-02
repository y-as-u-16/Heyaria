using UnityEngine;

namespace Heyaria.View
{
    /// <summary>腕か脚 1 本の曲げ方。どれも度で、まっすぐ下ろした形が 0。</summary>
    internal readonly struct LimbPose
    {
        /// <param name="swing">付け根を前へ上げる角度。後ろは負。</param>
        /// <param name="spread">付け根を外へ開く角度。</param>
        /// <param name="bend">ひじかひざを曲げる角度。</param>
        public LimbPose(float swing, float spread, float bend)
        {
            Swing = swing;
            Spread = spread;
            Bend = bend;
        }

        public float Swing { get; }

        public float Spread { get; }

        public float Bend { get; }

        public static LimbPose Lerp(LimbPose from, LimbPose to, float t)
        {
            return new LimbPose(Mathf.Lerp(from.Swing, to.Swing, t), Mathf.Lerp(from.Spread, to.Spread, t), Mathf.Lerp(from.Bend, to.Bend, t));
        }
    }

    /// <summary>住む人の体の形。長さは、身長を 4 とした体の中の長さ。</summary>
    internal readonly struct ResidentPose
    {
        /// <summary>まっすぐ立ったときの、腰の高さ。</summary>
        public const float StandingHip = 2.08f;

        /// <param name="hip">腰の高さ。</param>
        /// <param name="lean">背中を前へ倒す角度。</param>
        /// <param name="nod">頭を前へ倒す角度。</param>
        /// <param name="twist">腰をひねる角度。</param>
        /// <param name="leftArm">左腕。</param>
        /// <param name="rightArm">右腕。</param>
        /// <param name="leftLeg">左脚。</param>
        /// <param name="rightLeg">右脚。</param>
        /// <param name="eyes">目の開き具合。1 で開き、0 で閉じる。</param>
        public ResidentPose(float hip, float lean, float nod, float twist, LimbPose leftArm, LimbPose rightArm, LimbPose leftLeg, LimbPose rightLeg, float eyes = 1f)
        {
            Hip = hip;
            Lean = lean;
            Nod = nod;
            Twist = twist;
            LeftArm = leftArm;
            RightArm = rightArm;
            LeftLeg = leftLeg;
            RightLeg = rightLeg;
            Eyes = eyes;
        }

        public float Hip { get; }

        public float Lean { get; }

        public float Nod { get; }

        public float Twist { get; }

        public LimbPose LeftArm { get; }

        public LimbPose RightArm { get; }

        public LimbPose LeftLeg { get; }

        public LimbPose RightLeg { get; }

        public float Eyes { get; }

        public static ResidentPose Lerp(ResidentPose from, ResidentPose to, float t)
        {
            return new ResidentPose(
                Mathf.Lerp(from.Hip, to.Hip, t),
                Mathf.Lerp(from.Lean, to.Lean, t),
                Mathf.Lerp(from.Nod, to.Nod, t),
                Mathf.Lerp(from.Twist, to.Twist, t),
                LimbPose.Lerp(from.LeftArm, to.LeftArm, t),
                LimbPose.Lerp(from.RightArm, to.RightArm, t),
                LimbPose.Lerp(from.LeftLeg, to.LeftLeg, t),
                LimbPose.Lerp(from.RightLeg, to.RightLeg, t),
                Mathf.Lerp(from.Eyes, to.Eyes, t));
        }
    }
}
