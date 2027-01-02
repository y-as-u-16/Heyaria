using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.RequestSamples;

namespace Heyaria.Rules.Tests
{
    /// <summary>つづきの依頼が、自分の作った部屋から始まって、考えれば必ず解けることを確かめる。</summary>
    public class FollowUpDataTests
    {
        [TestCaseSource(typeof(RequestSamples), nameof(FollowUps))]
        public void 同じ人から届き前の希望を残して新しい希望が2つとおまかせが増える(string id)
        {
            var request = Load(id);
            var before = Load(request.Continues.RequestId);
            var knownIds = before.Wishes.Select(wish => wish.Id).ToList();

            Assert.That(request.Name, Is.EqualTo(before.Name));
            Assert.That(request.OpensAfter, Does.Contain(before.Id), "引き渡す前の部屋からは始められない");
            Assert.That(request.Wishes.Count(wish => knownIds.Contains(wish.Id)), Is.EqualTo(2));
            Assert.That(request.Wishes.Count(wish => !knownIds.Contains(wish.Id) && wish.Mood == null), Is.EqualTo(2));
            Assert.That(knownIds, Has.No.Member(request.Mood.Id), "おまかせは、前とちがうものにする");
        }

        [TestCaseSource(typeof(RequestSamples), nameof(FollowUps))]
        public void 前の希望をすべてかなえた部屋に要る家具を足しただけでは必須がまずそろわない(string id)
        {
            var request = Load(id);
            var previous = Load(request.Continues.RequestId);
            var decorated = Enumerable.Range(1, 3).Select(seed => FindGrantingAll(previous, seed)).ToList();

            AssertRarelyReady(request, decorated, "飾った部屋から");
            AssertRarelyReady(request, decorated.Select(room => Undecorated(previous, room)).ToList(), "飾らなかった部屋から");
        }

        private static void AssertRarelyReady(ResidentRequest request, IReadOnlyList<RoomLayout> rooms, string from)
        {
            var added = rooms.SelectMany(room => Cells(room).Select(near => WithAccessories(room, near, NeededFor(request)))).ToList();
            var handy = rooms.Select(room => WithAccessories(room, NearCenter, NeededFor(request)));
            var ready = added.Count(layout => request.HandOverStateOf(layout) == HandOverState.Ready);

            Assert.That((double)ready / added.Count, Is.LessThan(0.05), $"{from}: 見ている場所によっては、考えずに引き渡せてしまう");
            Assert.That(handy.Select(request.HandOverStateOf), Has.None.EqualTo(HandOverState.Ready), $"{from}: 部屋の真ん中を見て足しただけで引き渡せてしまう");
        }

        [TestCaseSource(typeof(RequestSamples), nameof(FollowUps))]
        public void どの家具を残しても動かしても気づいて話す(string id)
        {
            var request = Load(id);
            var before = WithAccessoriesFor(request);
            var moved = before.Placements.Where(item => !item.Furniture.IsAccessory).Aggregate(before, (layout, item) => Nudged(layout, item));

            foreach (var item in before.Placements.Where(item => !item.Furniture.IsAccessory))
            {
                Assert.That(MemoryCount(request, Nudged(before, item), before), Is.EqualTo(2), $"{item.Furniture.Name}だけ動かした");
                Assert.That(MemoryCount(request, LayoutSearch.Replace(moved, item), before), Is.EqualTo(2), $"{item.Furniture.Name}だけ残した");
            }
        }

        [TestCaseSource(typeof(RequestSamples), nameof(FollowUps))]
        public void 置き方が違えば引き渡しのセリフも違う(string id)
        {
            var request = Load(id);
            var before = WithAccessoriesFor(request);

            var speeches = ReadyLayouts(request).Select(layout => string.Join("\n", request.SpeechFor(layout, before))).Distinct().ToList();

            Assert.That(speeches.Count, Is.GreaterThanOrEqualTo(4));
        }

        [TestCase("mio-2", "机は窓のそば", "desk-1")]
        [TestCase("sota-2", "寝室の窓の光", "bed-1")]
        [TestCase("sota-2", "リビングの窓", "bed-1")]
        [TestCase("haru-2", "寝室の大きな窓", "table-1")]
        [TestCase("haru-2", "リビングの窓の光", "table-1")]
        public void セリフに出る窓のそばに家具がある(string id, string phrase, string furniture)
        {
            var request = Load(id);
            var windows = Initial.Room.Goals.Where(goal => !phrase.Contains("寝室") || goal.Id == "win1").Where(goal => !phrase.Contains("リビング") || goal.Id == "win2").SelectMany(goal => goal.Cells).ToList();

            var said = ReadyLayouts(request).Where(layout => request.SpeechFor(layout).Any(line => line.Contains(phrase))).ToList();

            Assert.That(said, Is.Not.Empty, "このセリフを言う置き方が無い");
            Assert.That(said.Where(layout => !layout.Get(furniture).Footprint.Cells().Any(cell => windows.Any(window => System.Math.Abs(window.X - cell.X) <= 2 && System.Math.Abs(window.Y - cell.Y) <= 2))), Is.Empty);
        }

        private static RoomLayout Nudged(RoomLayout layout, PlacedFurniture item) => layout.Move(item.Id, new GridPoint(item.Position.X + 1, item.Position.Y));

        private static int MemoryCount(ResidentRequest request, RoomLayout layout, RoomLayout before) => request.SpeechFor(layout, before).Count - request.SpeechFor(layout).Count;
    }
}
