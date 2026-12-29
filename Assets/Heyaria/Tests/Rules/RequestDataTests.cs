using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    /// <summary>アプリに入っている 3 人の依頼が、考えれば必ず解けることを確かめる。</summary>
    public class RequestDataTests
    {
        private const int SearchTries = 30;

        private static readonly string[] Ids = { "haru", "sota", "mio" };
        private static readonly FurnitureCatalog Catalog = RoomDataLoader.LoadCatalog(ReadData("furniture.json"));
        private static readonly RoomLayout Initial = RoomDataLoader.LoadRoom(ReadData("Rooms/1ldk-a.json"), Catalog);

        private static readonly Dictionary<string, IReadOnlyList<RoomLayout>> Solutions = new Dictionary<string, IReadOnlyList<RoomLayout>>();

        private static string ReadData(string name, [CallerFilePath] string thisFile = "")
        {
            return File.ReadAllText(Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "Data", name));
        }

        private static ResidentRequest Load(string id) => RequestLoader.Load(ReadData($"Requests/{id}.json"), Initial.Room, Catalog);

        [TestCaseSource(nameof(Ids))]
        public void 依頼は必須が2つで希望は3つか4つ(string id)
        {
            var request = Load(id);

            Assert.That(request.Id, Is.EqualTo(id), "ファイル名と id をそろえる");
            Assert.That(request.Wishes.Count(wish => wish.IsRequired), Is.EqualTo(2));
            Assert.That(request.Wishes.Count, Is.InRange(3, 4));
        }

        [TestCaseSource(nameof(Ids))]
        public void 最初の配置では必須がどれもかなっていない(string id)
        {
            var request = Load(id);

            Assert.That(request.GrantedIn(Initial).Where(wish => wish.IsRequired), Is.Empty);
            Assert.That(request.HandOverStateOf(Initial), Is.EqualTo(HandOverState.WishesLeft));
        }

        [TestCaseSource(nameof(Ids))]
        public void 家具を1つ動かすだけでは必須がそろわない(string id)
        {
            var request = Load(id);

            Assert.That(OneMoveFrom(Initial).Count(layout => request.HandOverStateOf(layout) == HandOverState.Ready), Is.Zero);
        }

        [TestCaseSource(nameof(Ids))]
        public void すべての希望を同時にかなえる置き方がある(string id)
        {
            var request = Load(id);

            var found = LayoutSearch.Find(WithAccessoriesFor(request), layout => request.Wishes.Count(wish => !wish.IsGranted(layout)), SearchTries);

            Assert.That(found, Is.Not.Null, "見つからなければ、希望どうしがぶつかりすぎている");
            Assert.That(PlacementRules.InspectAll(found).Overlaps, Is.Empty);
            Assert.That(PlacementRules.InspectAll(found).BlockedGoals, Is.Empty);
            Assert.That(request.GrantedIn(found).Count, Is.EqualTo(request.Wishes.Count));
            Assert.That(request.HandOverStateOf(found), Is.EqualTo(HandOverState.Ready));
        }

        [TestCaseSource(nameof(Ids))]
        public void 置き方が違えば引き渡しのセリフも違う(string id)
        {
            var request = Load(id);

            var speeches = SolutionsOf(request).Select(layout => string.Join("\n", request.SpeechFor(layout))).Distinct().ToList();

            Assert.That(speeches.Count, Is.GreaterThanOrEqualTo(4));
        }

        [TestCase("haru", "大きな窓のそばに、描く机", "table-1", true)]
        [TestCase("haru", "ドアの向こうの寝室", "sofa-1", false)]
        [TestCase("sota", "リビングの奥", "bed-1", false)]
        [TestCase("sota", "部屋のすみの", "bed-1", false)]
        [TestCase("mio", "奥の部屋にお茶のテーブル", "table-1", true)]
        public void セリフに出る場所と家具のある部屋が合っている(string id, string phrase, string furniture, bool isInBedroom)
        {
            var request = Load(id);
            var bedroom = new CellRect(new GridPoint(1, 1), 7, 6);

            var said = ReadyLayouts(request).Where(layout => request.SpeechFor(layout).Any(line => line.Contains(phrase))).ToList();

            Assert.That(said, Is.Not.Empty, "このセリフを言う置き方が無い");
            Assert.That(said.Where(layout => layout.Get(furniture).Footprint.Cells().Any(bedroom.Contains) != isInBedroom)
                .Select(layout => $"{layout.Get(furniture).Footprint}"), Is.Empty);
        }

        [Test]
        public void お茶の希望の色が付いた床にテーブルをかけるとかなう()
        {
            var tea = Load("mio").Wishes.Single(wish => wish.Id == "tea");
            var sofaInTheMiddle = LayoutSearch.Replace(Initial, new PlacedFurniture("sofa-1", Initial.Get("sofa-1").Furniture, new GridPoint(6, 9), Rotation.Deg180));

            var marks = tea.MarksIn(sofaInTheMiddle).Cells;
            var touching = OneMoveFrom(sofaInTheMiddle).Where(layout => layout.Get("table-1") != sofaInTheMiddle.Get("table-1"))
                .Where(layout => layout.Get("table-1").Footprint.Cells().Any(marks.Contains)).ToList();

            Assert.That(touching, Is.Not.Empty);
            Assert.That(touching.Where(layout => !tea.IsGranted(layout)), Is.Empty);
        }

        [Test]
        public void 三人の必須をひとつの置き方でまとめてかなえてはいない()
        {
            var firstSolutions = Ids.Select(Load).ToDictionary(request => request, request => LayoutSearch.Find(Initial,
                layout => request.Wishes.Count(wish => wish.IsRequired && !wish.IsGranted(layout)), SearchTries));

            foreach (var solution in firstSolutions.Values)
            {
                Assert.That(firstSolutions.Keys.Count(request => request.HandOverStateOf(solution) == HandOverState.Ready), Is.LessThan(3));
            }
        }

        /// <summary>引き渡せる置き方を、いくつもの解と、そこから 1 つ動かしたものから集める。</summary>
        private static IEnumerable<RoomLayout> ReadyLayouts(ResidentRequest request)
        {
            return SolutionsOf(request).SelectMany(OneMoveFrom).Where(layout => request.HandOverStateOf(layout) == HandOverState.Ready);
        }

        /// <summary>必須をすべてかなえる、いろいろな置き方。探すのに時間がかかるので、テストの間で使い回す。</summary>
        private static IReadOnlyList<RoomLayout> SolutionsOf(ResidentRequest request)
        {
            int CountLeft(RoomLayout layout) => request.Wishes.Count(wish => wish.IsRequired && !wish.IsGranted(layout));

            if (!Solutions.ContainsKey(request.Id)) Solutions[request.Id] = Enumerable.Range(1, 12).Select(seed => LayoutSearch.Find(Initial, CountLeft, SearchTries, seed)).ToList();
            return Solutions[request.Id];
        }

        /// <summary>植物の希望のために、足せる植物をすべて足しておく。</summary>
        private static RoomLayout WithAccessoriesFor(ResidentRequest request)
        {
            if (request.Id != "haru") return Initial;

            Catalog.TryGet("plant", out var plant);
            return Enumerable.Range(0, plant.Limit).Aggregate(Initial, (layout, _) => AccessoryRules.Add(layout, plant, new GridPoint(8, 9)).Layout);
        }

        private static IEnumerable<RoomLayout> OneMoveFrom(RoomLayout start)
        {
            var map = start.Room.Map;
            return start.Placements.SelectMany(item => new CellRect(new GridPoint(0, 0), map.Width, map.Depth).Cells()
                .SelectMany(cell => new[] { Rotation.Deg0, Rotation.Deg90, Rotation.Deg180, Rotation.Deg270 }
                    .Select(rotation => LayoutSearch.Replace(start, new PlacedFurniture(item.Id, item.Furniture, cell, rotation)))));
        }
    }
}
