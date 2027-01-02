using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>住む人の動き。時間か、歩いた長さから、そのときの体の形を決める。</summary>
    internal static class ResidentMotion
    {
        // 1 歩で進むマス。歩幅と足の振れが合わないと、床の上をすべって見える
        private const float CellsPerStep = 1.25f;
        private const float BreathSeconds = 3.6f;
        private const float YogaSeconds = 5f;
        private const float DanceSeconds = 1.1f;
        private static readonly LimbPose Straight = new LimbPose(0f, 3f, 2f);

        /// <summary>ベッドの上で、足をのばして座る形。</summary>
        public static ResidentPose SittingOnBed { get; } = new ResidentPose(ResidentPose.StandingHip, 0f, 0f, 0f, new LimbPose(25f, 8f, 15f), new LimbPose(25f, 8f, 15f), new LimbPose(88f, 5f, 2f), new LimbPose(88f, 5f, 2f));

        /// <param name="distance">歩き始めてからのマス。</param>
        /// <param name="strength">足の振りの大きさ。止まっていれば 0、歩いていれば 1。</param>
        public static ResidentPose Walking(float distance, float strength)
        {
            var swing = Mathf.Sin(distance / CellsPerStep * Mathf.PI) * strength;
            LimbPose Leg(float side) => new LimbPose(side * 27f, 1f, strength * 6f + Mathf.Max(0f, -side) * 32f);
            LimbPose Arm(float side) => new LimbPose(side * 24f, 7f, 12f + strength * 10f);
            var hip = ResidentPose.StandingHip - 0.06f * Mathf.Abs(swing);
            return new ResidentPose(hip, 2f * strength, 0f, swing * 5f, Arm(-swing), Arm(swing), Leg(swing), Leg(-swing));
        }

        /// <param name="kind">過ごし方。</param>
        /// <param name="time">過ごし始めてからの秒数。</param>
        /// <param name="seatHip">座るときの腰の高さ。</param>
        public static ResidentPose Staying(StayKind kind, float time, float seatHip)
        {
            var breath = Mathf.Sin(time / BreathSeconds * 2f * Mathf.PI);
            switch (kind)
            {
                case StayKind.Sit: return Sitting(breath, time, seatHip);
                case StayKind.Sleep: return Sleeping(breath);
                case StayKind.Yoga: return Yoga(time);
                case StayKind.Dance: return Dancing(time);
                default: return Looking(breath, time);
            }
        }

        private static ResidentPose Looking(float breath, float time)
        {
            var tilt = Mathf.Sin(time * 0.9f) * 4f;
            var behind = new LimbPose(-22f, -8f, 38f);
            return new ResidentPose(ResidentPose.StandingHip, -2f + breath, -6f + tilt, 0f, behind, behind, Straight, Straight);
        }

        private static ResidentPose Sitting(float breath, float time, float seatHip)
        {
            // ひざから下がまっすぐ床へ下りるように、もものななめと同じだけ曲げる
            var leg = new LimbPose(76f, 4f, 76f);
            var arm = new LimbPose(30f + breath, 8f, 42f);
            return new ResidentPose(seatHip, -7f + breath, Mathf.Sin(time * 0.8f) * 5f, 0f, arm, arm, leg, leg);
        }

        private static ResidentPose Sleeping(float breath)
        {
            return new ResidentPose(ResidentPose.StandingHip, 0f, 4f, 0f, new LimbPose(5f + breath * 2f, 20f, 16f), new LimbPose(3f + breath * 2f, 14f, 8f), new LimbPose(3f, 5f, 5f), new LimbPose(10f, 9f, 20f), 0f);
        }

        /// <summary>両手を上げて伸びる形と、足を開いて腕を広げる形を、ゆっくり行き来する。</summary>
        private static ResidentPose Yoga(float time)
        {
            var reach = new ResidentPose(ResidentPose.StandingHip, -4f, -8f, 0f, new LimbPose(0f, 172f, 4f), new LimbPose(0f, 172f, 4f), Straight, Straight);
            var open = new LimbPose(0f, 33f, 0f);
            var wide = new ResidentPose(ResidentPose.StandingHip - 0.3f, 0f, 0f, 0f, new LimbPose(0f, 90f, 2f), new LimbPose(0f, 90f, 2f), open, open);
            return ResidentPose.Lerp(reach, wide, Mathf.SmoothStep(0f, 1f, 0.5f - 0.75f * Mathf.Cos(time / YogaSeconds * 2f * Mathf.PI)));
        }

        private static ResidentPose Dancing(float time)
        {
            var beat = Mathf.Sin(time / DanceSeconds * 2f * Mathf.PI);
            var bounce = Mathf.Abs(beat);
            LimbPose Arm(float side) => new LimbPose(20f, 75f + side * 70f, 30f - side * 15f);
            LimbPose Leg(float side) => new LimbPose(10f + 34f * Mathf.Max(0f, side), 8f, 14f + 52f * Mathf.Max(0f, side));
            return new ResidentPose(ResidentPose.StandingHip - 0.04f - 0.07f * (1f - bounce), 3f, beat * 6f, beat * 22f, Arm(beat), Arm(-beat), Leg(beat), Leg(-beat));
        }
    }
}
