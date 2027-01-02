using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>ある瞬間の、住む人の場所と向きと体の形。</summary>
    internal readonly struct ResidentMoment
    {
        public ResidentMoment(Vector3 position, Quaternion rotation, ResidentPose pose)
        {
            Position = position;
            Rotation = rotation;
            Pose = pose;
        }

        public Vector3 Position { get; }

        public Quaternion Rotation { get; }

        public ResidentPose Pose { get; }

        /// <param name="poseSpeed">体の形を変える速さ。1 なら移動と同時に終わり、2 なら半分の所で終わる。</param>
        public static ResidentMoment Lerp(ResidentMoment from, ResidentMoment to, float t, float poseSpeed)
        {
            var eased = Mathf.SmoothStep(0f, 1f, t);
            var position = Vector3.Lerp(from.Position, to.Position, eased);
            // ベッドのふちを突き抜けないように、低くなるのはあとにする
            position.y = Mathf.Lerp(from.Position.y, to.Position.y, Mathf.Clamp01(eased * 2.5f - 1.5f));
            return new ResidentMoment(position, Quaternion.Slerp(from.Rotation, to.Rotation, eased), ResidentPose.Lerp(from.Pose, to.Pose, Mathf.Clamp01(eased * poseSpeed)));
        }
    }

    /// <summary>住む人 1 人の時間割。歩いて、向きを変えて、座るなどして過ごすことを繰り返す。</summary>
    internal sealed class ResidentTimeline
    {
        private const float TurnSeconds = 0.4f;
        private const float SettleSeconds = 0.9f;
        private const float ReclineSeconds = 1f;
        // ベッドのふちに着く前に、脚を上げきる速さ
        private const float LegsUpSpeed = 4f;
        // 入った所で、部屋を見わたす長さ
        private const float ArriveSeconds = 1.2f;
        // 家具や窓をながめてから、こちらを向くまで
        private const float GazeSeconds = 1f;
        private const float TurnBackSeconds = 0.7f;
        private const float EarlierStaySeconds = SceneWords.LongestSeconds;
        // 歩き始めと歩き終わりで、足の振りを大きくしたり小さくしたりする長さ
        private const float StrideCells = 0.6f;

        // 3 つの雰囲気のソファといすの座面は、どれもほぼこの高さ
        private const float SeatHeight = 0.86f;
        private const float HipAboveSeat = 0.17f;
        private const float MattressHeight = 1.02f;
        private const float BackThickness = 0.2f;
        // 足が座面の前へ出るように、ソファは浅く座る。いすは小さいので、背もたれの近くに座る
        private const float SofaForward = 0.4f;
        private const float ChairForward = -0.08f;
        private const float PillowToEdge = 0.78f;
        private const float HeadHeight = 3.62f;

        private readonly List<(float Start, Func<float, ResidentMoment> Show)> parts = new List<(float, Func<float, ResidentMoment>)>();
        private readonly IReadOnlyList<(Stay Stay, ResidentPath Path)> visits;
        private readonly float scale;

        /// <param name="person">過ごす場所の並び。</param>
        /// <param name="strolling">立てるマス。</param>
        /// <param name="scale">体の中の長さ 1 が、何マスか。</param>
        public ResidentTimeline(ResidentStay person, Strolling strolling, float scale)
        {
            this.scale = scale;
            visits = person.Stays.Select(stay => (stay, new ResidentPath(stay.Route, cell => strolling.CanStandAt(cell) && !person.Avoided.Contains(cell)))).ToList();
            WalkLength = visits.Sum(visit => visit.Path.Length);
            StillSeconds = ArriveSeconds + visits.Count * (TurnSeconds + SettleSeconds) + (visits.Count - 1) * (EarlierStaySeconds + SettleSeconds) + visits.Count(visit => visit.Stay.Kind == StayKind.Sleep) * ReclineSeconds;
        }

        /// <summary>歩く長さの合計。単位はマス。</summary>
        public float WalkLength { get; }

        /// <summary>最後の場所に落ち着くまでの、歩いていない秒数。</summary>
        public float StillSeconds { get; }

        /// <summary>それぞれの過ごす場所に落ち着く時刻。</summary>
        public IReadOnlyList<float> SettledAt { get; private set; } = Array.Empty<float>();

        /// <summary>最後の場所での、体の正面の向き。眠っていれば、足の向き。</summary>
        public Vector3 LastFront
        {
            get
            {
                var stay = visits[visits.Count - 1].Stay;
                return stay.Kind == StayKind.Look ? Vector3.back : ToWorld((float)stay.FaceX, (float)stay.FaceY).normalized;
            }
        }

        /// <param name="start">部屋に入る時刻。</param>
        /// <param name="speed">1 秒に歩くマス。</param>
        /// <returns>最後の場所に落ち着く時刻。</returns>
        public float Plan(float start, float speed)
        {
            parts.Clear();
            var settled = new List<float>();
            parts.Add((start, _ => WalkingAt(visits[0].Path, 0f)));
            var time = start + ArriveSeconds;
            for (var i = 0; i < visits.Count; i++)
            {
                var (stay, path) = visits[i];
                time = AddWalk(time, path, speed);
                var arrived = WalkingAt(path, path.Length);
                var facing = new ResidentMoment(arrived.Position, stay.Kind == StayKind.Sleep ? arrived.Rotation : Facing(stay), arrived.Pose);
                time = AddChange(time, TurnSeconds, arrived, _ => facing);
                if (stay.Kind == StayKind.Sleep)
                {
                    time = AddChange(time, SettleSeconds, facing, _ => OnBed(stay, 0f, 0f), LegsUpSpeed);
                    parts.Add((time, later => OnBed(stay, 0f, Mathf.SmoothStep(0f, 1f, later / ReclineSeconds))));
                    time += ReclineSeconds;
                }
                else
                {
                    time = AddChange(time, SettleSeconds, facing, later => Resting(stay, later));
                }

                parts.Add((time, later => Resting(stay, later)));
                settled.Add(time);
                if (i == visits.Count - 1) break;

                time += EarlierStaySeconds;
                var leaving = Resting(stay, EarlierStaySeconds);
                var next = WalkingAt(visits[i + 1].Path, 0f);
                time = AddChange(time, SettleSeconds, leaving, _ => next);
            }

            SettledAt = settled.AsReadOnly();
            return time;
        }

        /// <param name="time">場面が始まってからの秒数。落ち着いたあとは、いつまでも過ごし続ける。</param>
        public ResidentMoment At(float time)
        {
            var (start, show) = parts.LastOrDefault(part => part.Start <= time);
            return show == null ? parts[0].Show(0f) : show(time - start);
        }

        private float AddWalk(float start, ResidentPath path, float speed)
        {
            if (path.Length <= 0f) return start;

            parts.Add((start, time => WalkingAt(path, Mathf.Min(time * speed, path.Length))));
            return start + path.Length / speed;
        }

        private float AddChange(float start, float seconds, ResidentMoment from, Func<float, ResidentMoment> to, float poseSpeed = 1f)
        {
            parts.Add((start, time => ResidentMoment.Lerp(from, to(0f), Mathf.Clamp01(time / seconds), poseSpeed)));
            return start + seconds;
        }

        private static ResidentMoment WalkingAt(ResidentPath path, float distance)
        {
            var strength = Mathf.Clamp01(Mathf.Min(distance, path.Length - distance) / StrideCells);
            var spot = path.At(distance);
            var heading = path.HeadingAt(distance);
            // 歩かないときは、玄関から部屋の奥を向く
            if (heading.sqrMagnitude < 0.0001f) heading = Vector2.down;
            return new ResidentMoment(ToWorld(spot.x, spot.y), Upright(heading.x, heading.y), ResidentMotion.Walking(distance, strength));
        }

        private ResidentMoment Resting(Stay stay, float time)
        {
            var face = new Vector2((float)stay.FaceX, (float)stay.FaceY);
            var spot = new Vector2((float)stay.X, (float)stay.Y);
            var pose = ResidentMotion.Staying(stay.Kind, time, SeatHeight / scale + HipAboveSeat);
            switch (stay.Kind)
            {
                case StayKind.Sit:
                    spot += face * (stay.Item.Furniture.Width == 1 ? ChairForward : SofaForward);
                    return new ResidentMoment(ToWorld(spot.x, spot.y), Facing(stay), pose);
                case StayKind.Sleep:
                    return OnBed(stay, time, 1f);
                case StayKind.Look:
                    return new ResidentMoment(ToWorld(spot.x, spot.y), TurningBack(stay, time), pose);
                default:
                    return new ResidentMoment(ToWorld(spot.x, spot.y), Facing(stay), pose);
            }
        }

        /// <param name="recline">上半身の倒し具合。0 で足をのばして座り、1 で横になる。</param>
        private ResidentMoment OnBed(Stay stay, float time, float recline)
        {
            var toHead = -ToWorld((float)stay.FaceX, (float)stay.FaceY);
            // 頭が枕の真ん中に来るように、腰の位置を決める。倒れる間も腰は動かさない
            var hipToHead = (HeadHeight - ResidentPose.StandingHip) * scale;
            var hip = ToWorld((float)stay.X, (float)stay.Y) + toHead * (stay.Item.Furniture.Width / 2f - PillowToEdge - hipToHead) + Vector3.up * (MattressHeight + BackThickness);
            var rotation = Quaternion.Slerp(Facing(stay), Quaternion.LookRotation(Vector3.down, toHead), recline);
            var pose = ResidentPose.Lerp(ResidentMotion.SittingOnBed, ResidentMotion.Staying(StayKind.Sleep, time, 0f), recline);
            return new ResidentMoment(hip - rotation * Vector3.up * (ResidentPose.StandingHip * scale), rotation, pose);
        }

        /// <summary>ながめたあと、始めのカメラの側へ振り向く。</summary>
        private static Quaternion TurningBack(Stay stay, float time)
        {
            var turned = Mathf.SmoothStep(0f, 1f, (time - GazeSeconds) / TurnBackSeconds);
            return Quaternion.Euler(0f, Mathf.LerpAngle(Facing(stay).eulerAngles.y, 0f, turned), 0f);
        }

        private static Quaternion Facing(Stay stay) => Upright((float)stay.FaceX, (float)stay.FaceY);

        // 体の正面は Z の負の向きなので、進む向きの反対を Z に合わせる
        private static Quaternion Upright(float x, float y) => Quaternion.LookRotation(-ToWorld(x, y), Vector3.up);

        private static Vector3 ToWorld(float x, float y) => new Vector3(x, 0f, -y);
    }
}
