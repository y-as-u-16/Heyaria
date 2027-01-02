using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.TestRooms;

namespace Heyaria.Rules.Tests
{
    /// <summary>引き渡した部屋で、住む人がどこを歩いて、どこで過ごすか。</summary>
    public class StayPlannerTests
    {
        private static readonly Furniture Chair = new Furniture("chair", "いす", 1, 1);
        private static readonly Room Open = Walled(9, 9);

        [Test]
        public void ソファには前から歩いて行き正面を向いて座る()
        {
            var stay = Single(Layout(Open, Place("s", Sofa, 4, 5)), new StayWish(StayKind.Sit, Sofa));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Sit));
            Assert.That((stay.X, stay.Y), Is.EqualTo((5.5, 5.5)), "はしのひじ掛けではなく、真ん中に座る");
            Assert.That((stay.FaceX, stay.FaceY), Is.EqualTo((0.0, 1.0)));
            Assert.That(stay.Route.Last(), Is.EqualTo(new GridPoint(5, 6)));
            Assert.That(stay.Item.Id, Is.EqualTo("s"));
        }

        [Test]
        public void 前がふさがったソファには座らず窓へ行く()
        {
            var stay = Single(Layout(Open, Place("s", Sofa, 4, 5), Place("a", Bed, 3, 6)), new StayWish(StayKind.Sit, Sofa));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Look));
            Assert.That(stay.Route.Last(), Is.EqualTo(new GridPoint(9, 9)));
        }

        [TestCase(Rotation.Deg0, 1, 0)]
        [TestCase(Rotation.Deg90, 0, 1)]
        [TestCase(Rotation.Deg180, -1, 0)]
        [TestCase(Rotation.Deg270, 0, -1)]
        public void ベッドでは頭を枕に向けて眠る(Rotation rotation, int faceX, int faceY)
        {
            var stay = Single(Layout(Open, Place("b", Bed, 3, 3, rotation)), new StayWish(StayKind.Sleep, Bed));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Sleep));
            Assert.That((stay.FaceX, stay.FaceY), Is.EqualTo(((double)faceX, (double)faceY)));
        }

        [Test]
        public void 机に寄せたいすには横から座る()
        {
            var stay = Single(Layout(Open, Place("c", Chair, 5, 5), Place("d", Sofa, 4, 6)), new StayWish(StayKind.Sit, Chair));

            Assert.That((stay.X, stay.Y), Is.EqualTo((5.5, 5.5)));
            Assert.That(stay.Route.Last(), Is.Not.EqualTo(new GridPoint(5, 6)));
        }

        [TestCase(Rotation.Deg0)]
        [TestCase(Rotation.Deg90)]
        [TestCase(Rotation.Deg180)]
        [TestCase(Rotation.Deg270)]
        public void いすには背もたれの側から座らない(Rotation rotation)
        {
            var stay = Single(Layout(Open, Place("c", Chair, 5, 5, rotation)), new StayWish(StayKind.Sit, Chair));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Sit));
            Assert.That(stay.Route.Last(), Is.Not.EqualTo(new GridPoint(5 - (int)stay.FaceX, 5 - (int)stay.FaceY)));
        }

        [Test]
        public void ベッドには枕の側から入らない()
        {
            // 頭は左。手前は壁、奥は箱でふさがり、左と右だけが空いている
            var boxes = Enumerable.Range(3, Bed.Width).Select(x => Place($"box{x}", Box, x, 9 - Bed.Depth));
            var stay = Single(Layout(Open, boxes.Append(Place("b", Bed, 3, 10 - Bed.Depth)).ToArray()), new StayWish(StayKind.Sleep, Bed));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Sleep));
            Assert.That(stay.Route.Last().X, Is.EqualTo(3 + Bed.Width));
        }

        [Test]
        public void 体を動かすのはまわりが空いた床の真ん中()
        {
            var layout = Layout(Open, Place("b", Bed, 3, 1));

            var stay = Single(layout, new StayWish(StayKind.Yoga, null));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Yoga));
            Assert.That(new CellRect(stay.Route.Last().Offset(-2, -2), 5, 5).Cells().All(new Strolling(layout).CanStandAt), Is.True);
        }

        [Test]
        public void どこにも行けなければ玄関に立ち玄関に立てなければだれも来ない()
        {
            var shut = Layout(Open, Place("a", Box, 2, 1), Place("b", Box, 1, 2), Place("s", Sofa, 4, 5));
            var stay = Single(shut, new StayWish(StayKind.Sit, Sofa));
            Assert.That(stay.Route, Is.EqualTo(new[] { new GridPoint(1, 1) }));
            Assert.That(stay.Kind, Is.EqualTo(StayKind.Look));

            Assert.That(StayPlanner.Plan(Request(new StayWish(StayKind.Sit, Sofa)), Layout(Open, Place("a", Box, 1, 1))), Is.Empty);
        }

        [Test]
        public void かなっていない希望の場所では過ごさない()
        {
            var layout = Layout(Open, Place("s", Sofa, 4, 5));

            Assert.That(Single(layout, new StayWish(StayKind.Sit, Sofa, "near")).Kind, Is.EqualTo(StayKind.Look));
            Assert.That(Single(layout.Move("s", new GridPoint(6, 7)), new StayWish(StayKind.Sit, Sofa, "near")).Kind, Is.EqualTo(StayKind.Sit));
        }

        private static IEnumerable<object[]> Handed()
        {
            return RequestSamples.All.Select(id => new object[] { id });
        }

        [TestCaseSource(nameof(Handed))]
        public void アプリのどの依頼でもどの引き渡し方でも突き抜けずに過ごせる(string id)
        {
            var request = RequestSamples.Load(id);
            foreach (var layout in RequestSamples.ReadyLayouts(request))
            {
                var strolling = new Strolling(layout);
                var people = StayPlanner.Plan(request, layout);

                Assert.That(people.Select(person => person.Who), Is.EqualTo(request.Residents.Count == 0 ? new string[] { null } : request.Residents.Select(resident => resident.Name)));
                foreach (var person in people)
                {
                    var here = layout.Room.Entrance;
                    foreach (var stay in person.Stays)
                    {
                        Assert.That(stay.Route.First(), Is.EqualTo(here), "前にいた所から歩き出す");
                        Assert.That(stay.Route.All(strolling.CanStandAt), Is.True, "家具や壁を通らない");
                        Assert.That(stay.Route.Zip(stay.Route.Skip(1), (a, b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y)), Is.All.EqualTo(1), "1 マスずつ進む");
                        here = stay.Route.Last();
                    }
                }

                if (people.Count < 2) continue;

                var (first, second) = (people[0].Stays.Last(), people[1].Stays.Last());
                Assert.That(Math.Max(Math.Abs(first.X - second.X), Math.Abs(first.Y - second.Y)), Is.GreaterThanOrEqualTo(1), "2 人が重ならない");
                Assert.That(second.Route, Has.None.EqualTo(new GridPoint((int)first.X, (int)first.Y)), "先に着いた人を通り抜けない");
            }
        }

        [TestCaseSource(nameof(Handed))]
        public void すべてかなえた部屋では希望に合った過ごし方をする(string id)
        {
            var request = RequestSamples.Load(id);

            var people = StayPlanner.Plan(request, RequestSamples.FindGrantingAll(request));

            // 2 人の希望をすべてかなえると家具がこみ合い、あとの 1 人は座れないことがある
            Assert.That(people[0].Stays.Last().Kind, Is.Not.EqualTo(StayKind.Look), "ながめるだけで終わらず、くつろぐか体を動かす");
        }

        [TestCase("haru", StayKind.Sit, "sofa")]
        [TestCase("sota", StayKind.Sleep, "bed")]
        [TestCase("mio", StayKind.Yoga, null)]
        [TestCase("kaho-riku", StayKind.Sleep, "bed")]
        [TestCase("tome-mao", StayKind.Sit, "sofa")]
        public void すべてかなえるとその人らしい過ごし方が見られる(string id, StayKind kind, string furniture)
        {
            var request = RequestSamples.Load(id);

            var person = StayPlanner.Plan(request, RequestSamples.FindGrantingAll(request))[0];

            Assert.That(person.Stays.Select(stay => (stay.Kind, stay.Item?.Furniture.Id)), Does.Contain((kind, furniture)));
        }

        [Test]
        public void クッションは踏まずによける()
        {
            var cushion = new Furniture("cushion", "クッション", 1, 1, isWalkable: true);
            var layout = Layout(Open, Place("b", Bed, 3, 3), Place("c", cushion, 2, 1), Place("d", cushion, 3, 2));

            var stay = Single(layout, new StayWish(StayKind.Sleep, Bed));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Sleep));
            Assert.That(stay.Route, Has.None.EqualTo(new GridPoint(2, 1)).And.None.EqualTo(new GridPoint(3, 2)));
        }

        [TestCase(Rotation.Deg0)]
        [TestCase(Rotation.Deg90)]
        [TestCase(Rotation.Deg180)]
        [TestCase(Rotation.Deg270)]
        public void どの向きのソファでも先に座った人の足をよけて歩く(Rotation rotation)
        {
            var layout = Layout(Open, Place("s", Sofa, 4, 4, rotation), Place("b", Bed, 1, 7));
            var request = PairOf(new StayWish(StayKind.Sit, Sofa, who: "ア"), new StayWish(StayKind.Look, Bed, who: "イ"));

            var people = StayPlanner.Plan(request, layout);

            var sitting = people[0].Stays.Last();
            Assert.That(sitting.Kind, Is.EqualTo(StayKind.Sit));
            Assert.That(people[1].Avoided, Does.Contain(sitting.Route.Last()), "足を出すマス");
            Assert.That(people[1].Stays.SelectMany(stay => stay.Route), Has.None.EqualTo(sitting.Route.Last()));
        }

        [Test]
        public void 先の人がいるマスへ足が出るいすには座らない()
        {
            // 先の人は (9, 9) の窓辺に立つ
            var layout = Layout(Open, Place("c", Chair, 8, 9, Rotation.Deg270));

            var people = StayPlanner.Plan(PairOf(new StayWish(StayKind.Look, null, who: "ア"), new StayWish(StayKind.Sit, Chair, who: "イ")), layout);
            var alone = StayPlanner.Plan(PairOf(new StayWish(StayKind.Yoga, null, who: "ア"), new StayWish(StayKind.Sit, Chair, who: "イ")), layout);

            Assert.That(people[1].Stays.Single().Kind, Is.Not.EqualTo(StayKind.Sit));
            Assert.That(alone[1].Stays.Single().Kind, Is.EqualTo(StayKind.Sit));
        }

        [Test]
        public void 先の人が玄関から動けなければあとの人は入らない()
        {
            var shut = Layout(Open, Place("a", Box, 2, 1), Place("b", Box, 1, 2));

            var people = StayPlanner.Plan(PairOf(new StayWish(StayKind.Yoga, null, who: "ア"), new StayWish(StayKind.Yoga, null, who: "イ")), shut);

            Assert.That(people.Select(person => person.Who), Is.EqualTo(new[] { "ア" }));
        }

        [Test]
        public void ふたりの依頼ではそれぞれ自分の過ごし方をする()
        {
            var request = RequestSamples.Load("kaho-riku");

            var people = StayPlanner.Plan(request, RequestSamples.FindGrantingAll(request));

            Assert.That(people[0].Stays.Single().Kind, Is.EqualTo(StayKind.Sleep), "カホ");
            Assert.That(people[1].Stays.Single().Kind, Is.Not.EqualTo(StayKind.Sleep), "リク");
        }

        [Test]
        public void 壁に向いたいすには座らない()
        {
            var stay = Single(Layout(Open, Place("c", Chair, 5, 1, Rotation.Deg180)), new StayWish(StayKind.Sit, Chair));

            Assert.That(stay.Kind, Is.EqualTo(StayKind.Look));
        }

        private static Stay Single(RoomLayout layout, StayWish wish) => StayPlanner.Plan(Request(wish), layout).Single().Stays.Single();

        private static ResidentRequest Request(StayWish stay) => RequestOf(new[] { stay });

        private static ResidentRequest PairOf(params StayWish[] stays) => RequestOf(stays, new Resident("ア", "どうも"), new Resident("イ", "どうも"));

        private static ResidentRequest RequestOf(StayWish[] stays, params Resident[] residents)
        {
            var wishes = residents.Select(resident => resident.Name).DefaultIfEmpty()
                .Select(from => new Wish($"near{from}", "近い", "近づける", true, new[] { new NearCondition(Rules.Place.Of(Sofa), Rules.Place.AnyWindow, 1) }, Lines(), from));
            return new ResidentRequest("test", "テスト", "題", "手紙", wishes, "どうも", "ぜんぶ", Lines(), "では", residents: residents, stays: stays);
        }

        private static SpeechLines Lines() => new SpeechLines(new[] { ((IReadOnlyList<Condition>)new Condition[0], "近い") });
    }
}
