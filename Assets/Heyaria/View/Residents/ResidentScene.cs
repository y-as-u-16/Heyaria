using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>引き渡した部屋に住む人が入ってきて、希望をかなえた所で過ごす場面。道が無くても、とばしても、必ず終わる。</summary>
    internal sealed class ResidentScene : IDisposable
    {
        public const float ShortestSeconds = 10f;
        public const float LongestSeconds = 20f;
        private const float WalkSpeed = 3.2f;
        private const float SecondsBetweenPeople = 1.5f;
        private const float LastStaySeconds = 4.5f;
        private const float AppearSeconds = 0.35f;

        private readonly IReadOnlyList<Actor> actors;
        private float time;
        private bool isSkipped;

        /// <param name="request">引き渡した依頼。</param>
        /// <param name="layout">引き渡した配置。</param>
        /// <param name="createBody">見た目から体を作る。</param>
        public ResidentScene(ResidentRequest request, RoomLayout layout, Func<ResidentLook, ResidentBody> createBody)
        {
            var strolling = new Strolling(layout);
            actors = StayPlanner.Plan(request, layout).Select(person => new Actor(person, createBody(ResidentLook.Of(person.Who ?? request.Name)), strolling)).ToList();
            if (actors.Count == 0) return;

            var longestWalk = actors.Max(actor => actor.Timeline.WalkLength);
            // 遠い所でも時間内に着くように、みんな同じだけ速く歩く。別々にすると、あとの人が追いつく
            var left = LongestSeconds - LastStaySeconds - actors.Max(actor => actor.Timeline.StillSeconds) - (actors.Count - 1) * SecondsBetweenPeople;
            var speed = Mathf.Max(WalkSpeed, longestWalk / left);
            var settled = actors.Select((actor, index) => actor.Timeline.Plan(actor.Start = index * SecondsBetweenPeople, speed)).ToList();
            Seconds = Mathf.Max(ShortestSeconds, settled.Max() + LastStaySeconds);
            Follow(0f);
        }

        /// <summary>場面の長さ。だれも来られなければ 0。</summary>
        public float Seconds { get; }

        public bool IsOver => isSkipped || time >= Seconds;

        /// <summary>住む人の体の真ん中。寝ていると、足元から離れる。だれも来られないとき以外は、1 人以上いる。</summary>
        public IReadOnlyList<Vector3> Middles => Moments.Select(actor => actor.Moment.Position + actor.Moment.Rotation * Vector3.up * (ResidentPose.StandingHip * actor.Scale)).ToList();

        /// <summary>住む人の足元。</summary>
        internal IEnumerable<Vector3> Spots => Moments.Select(actor => actor.Moment.Position);

        private IEnumerable<(ResidentMoment Moment, float Scale)> Moments => actors.Where(actor => time >= actor.Start).Select(actor => (actor.Timeline.At(time), actor.Body.Scale));

        public void Skip() => isSkipped = true;

        public void Follow(float deltaTime)
        {
            time += deltaTime;
            foreach (var actor in actors)
            {
                var moment = actor.Timeline.At(time);
                // 玄関のドアは開かないので、入った所にふわっと現れる
                actor.Body.Show(moment.Position, moment.Rotation, moment.Pose, Mathf.SmoothStep(0f, 1f, (time - actor.Start) / AppearSeconds));
            }
        }

        public void Dispose()
        {
            foreach (var actor in actors) actor.Body.Dispose();
        }

        private sealed class Actor
        {
            public Actor(ResidentStay person, ResidentBody body, Strolling strolling)
            {
                Body = body;
                Timeline = new ResidentTimeline(person, strolling, body.Scale);
            }

            public ResidentBody Body { get; }

            public ResidentTimeline Timeline { get; }

            public float Start { get; set; }
        }
    }
}
