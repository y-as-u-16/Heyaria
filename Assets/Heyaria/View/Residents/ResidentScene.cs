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
        // カメラが大きく回っても、言葉の間に顔の側へ着くように、落ち着く前から回り始める
        private const float TurnAheadSeconds = 1f;

        private readonly IReadOnlyList<Actor> actors;
        private readonly SceneWords words;
        private readonly Actor star;
        private readonly float faceYaw;
        private readonly float faceFrom;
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
            var left = LongestSeconds - LastStaySeconds - (actors.Count - 1) * SceneWords.ShortestSeconds - actors.Max(actor => actor.Timeline.StillSeconds) - (actors.Count - 1) * SecondsBetweenPeople;
            var speed = Mathf.Max(WalkSpeed, longestWalk / left);
            var settled = actors.Select((actor, index) => actor.Timeline.Plan(actor.Start = index * SecondsBetweenPeople, speed)).ToList();
            words = new SceneWords(WordsOf(request));
            Seconds = Mathf.Max(ShortestSeconds, settled.Max() + LastStaySeconds, words.End);
            star = actors.FirstOrDefault(actor => actor.Person.Who == words.LastSpeaker) ?? actors[0];
            faceFrom = Mathf.Max(star.Timeline.SettledAt.Last(), words.LastStart) - TurnAheadSeconds;
            var resting = star.Timeline.At(star.Timeline.SettledAt.Last());
            faceYaw = FaceAngle.YawFor(layout, MiddleOf(star, resting), star.Timeline.LastFront, star.Person.Stays.Last().Item);
            Follow(0f);
        }

        /// <summary>場面の長さ。だれも来られなければ 0。</summary>
        public float Seconds { get; }

        public bool IsOver => isSkipped || time >= Seconds;

        /// <summary>住む人の体の真ん中。寝ていると、足元から離れる。だれも来られないとき以外は、1 人以上いる。</summary>
        public IReadOnlyList<Vector3> Middles => Present.Select(actor => MiddleOf(actor, actor.Timeline.At(time))).ToList();

        /// <summary>いま話している言葉。だれも話していなければ null。</summary>
        public SpokenLine Saying => words?.At(time);

        /// <summary>顔の側から寄って見る所。まだ歩いていれば null。</summary>
        public CloseUp? Face => star == null || time < faceFrom ? (CloseUp?)null : new CloseUp(MiddleOf(star, star.Timeline.At(time)), faceYaw);

        /// <summary>住む人の足元。</summary>
        internal IEnumerable<Vector3> Spots => Present.Select(actor => actor.Timeline.At(time).Position);

        private IEnumerable<Actor> Present => actors.Where(actor => time >= actor.Start);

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

        private static Vector3 MiddleOf(Actor actor, ResidentMoment moment) => moment.Position + moment.Rotation * Vector3.up * (ResidentPose.StandingHip * actor.Body.Scale);

        /// <summary>入ってきたときの挨拶と、過ごしながら言うひと言。言う順に並べる。</summary>
        private IEnumerable<(float Start, SpokenLine Line)> WordsOf(ResidentRequest request)
        {
            var hello = SpokenLine.Split(request.Greeting).Where(line => actors.Any(actor => actor.Person.Who == line.Who)).Select((line, index) => (index * SecondsBetweenPeople, line));
            var doing = actors.SelectMany(actor => actor.Person.Stays.Zip(actor.Timeline.SettledAt, (stay, at) => (Start: at, Line: new SpokenLine(actor.Person.Who, stay.Say))))
                .Where(word => word.Line.Words != null)
                .OrderBy(word => word.Start);
            return hello.Concat(doing);
        }

        private sealed class Actor
        {
            public Actor(ResidentStay person, ResidentBody body, Strolling strolling)
            {
                Person = person;
                Body = body;
                Timeline = new ResidentTimeline(person, strolling, body.Scale);
            }

            public ResidentStay Person { get; }

            public ResidentBody Body { get; }

            public ResidentTimeline Timeline { get; }

            public float Start { get; set; }
        }
    }
}
