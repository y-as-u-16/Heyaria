using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    /// <summary>アプリに入っている依頼と、その解き方の例。</summary>
    internal static class RequestSamples
    {
        private const int SearchTries = 30;
        private const int FewestSolutions = 4;

        // 2 人の依頼は 1 つ探すのに時間がかかり、全部探すと Unity のテストの時間切れ（3 分）にかかる
        private const int EnoughForPair = 6;

        // 希望がぶつかるように作ってあるので、1 つ探すのに時間がかかる
        private const int FollowUpSearchTries = 60;
        private static readonly int[] FirstLetterSeeds = Enumerable.Range(1, 12).ToArray();

        // 3 は、ミオさんのつづきを見つけられないまま 20 秒以上かかる
        private static readonly int[] FollowUpSeeds = { 1, 2, 4, 5 };

        /// <summary>つづきの依頼を除いた、はじめの手紙。</summary>
        public static readonly string[] FirstLetters = { "haru", "sota", "mio", "aoi", "gen" };

        public static readonly string[] FollowUps = { "mio-2", "sota-2", "haru-2" };

        /// <summary>1LDK B で 2 人が暮らす依頼。</summary>
        public static readonly string[] Pairs = { "kaho-riku", "tome-mao" };

        /// <summary>最初の配置から始まる依頼。</summary>
        public static readonly string[] Openings = FirstLetters.Concat(Pairs).ToArray();

        public static readonly string[] All = FirstLetters.Concat(FollowUps).Concat(Pairs).ToArray();

        public static readonly FurnitureCatalog Catalog = RoomDataLoader.LoadCatalog(ReadData("furniture.json"));

        public static readonly IReadOnlyList<RoomStyle> Styles = new[] { "nordic", "hotel", "classic" }.Select(id => RoomDataLoader.LoadStyle(ReadData($"Styles/{id}.json"), Catalog)).ToList();

        public static readonly RoomLayout Initial = RoomDataLoader.LoadRoom(ReadData("Rooms/1ldk-a.json"), Catalog);

        private static readonly RoomLayout InitialB = RoomDataLoader.LoadRoom(ReadData("Rooms/1ldk-b.json"), Catalog);

        public static readonly GridPoint NearCenter = new GridPoint(8, 9);

        /// <summary>色の希望がある依頼と、かなえるときに使う色。</summary>
        public static readonly IReadOnlyDictionary<string, string> WishedColors = new Dictionary<string, string> { ["haru"] = "blue", ["mio"] = "blue", ["aoi"] = "blue", ["gen"] = "sage" };

        private static readonly Dictionary<string, IReadOnlyList<RoomLayout>> Solutions = new Dictionary<string, IReadOnlyList<RoomLayout>>();

        private static readonly Dictionary<(string Request, string Wishes, int Seed), RoomLayout> Found = new Dictionary<(string Request, string Wishes, int Seed), RoomLayout>();

        public static ResidentRequest Load(string id) => RequestLoader.Load(ReadRequest(id), new[] { Initial.Room, InitialB.Room }, Catalog);

        /// <summary>この依頼の間取りの、最初の配置。</summary>
        public static RoomLayout InitialOf(ResidentRequest request) => request.Room == InitialB.Room ? InitialB : Initial;

        /// <summary>必須をすべてかなえる、いろいろな置き方。探すのに時間がかかるので、テストの間で使い回す。</summary>
        public static IReadOnlyList<RoomLayout> SolutionsOf(ResidentRequest request)
        {
            if (!Solutions.ContainsKey(request.Id))
            {
                // ハルさんの植物は必須に要らず、足すと探す所が増えて遅くなる
                var start = request.Id == "haru" ? Initial : WithAccessoriesFor(request);
                var required = request.Wishes.Where(wish => wish.IsRequired).ToList();
                Solutions[request.Id] = (request.Continues == null ? FirstLetterSeeds : FollowUpSeeds)
                    .Select(seed => FindGranting(request, required, start, seed)).Where(found => found != null).Take(Pairs.Contains(request.Id) ? EnoughForPair : int.MaxValue).ToList();
                Assert.That(Solutions[request.Id].Count, Is.GreaterThanOrEqualTo(FewestSolutions), "確かめるのに足りる数の置き方が見つからない");
            }

            return Solutions[request.Id];
        }

        /// <summary>引き渡せる置き方を、いくつもの解と、そこから 1 つ動かしたものから集める。</summary>
        public static IEnumerable<RoomLayout> ReadyLayouts(ResidentRequest request)
        {
            return SolutionsOf(request).SelectMany(OneMoveFrom).Where(layout => request.HandOverStateOf(layout) == HandOverState.Ready);
        }

        /// <summary>希望をすべてかなえる置き方。見つからなければ null。</summary>
        public static RoomLayout FindGrantingAll(ResidentRequest request, int seed = 1) => Decorated(request, FindGranting(request, request.Wishes.Where(wish => wish.Mood == null).ToList(), Painted(request, WithAccessories(WithAccessoriesFor(request), NearCenter, AccessoriesToMatch(request))), seed));

        /// <summary>色の希望に合うように塗る。色の希望が無ければ、そのまま返す。</summary>
        public static RoomLayout Painted(ResidentRequest request, RoomLayout layout)
        {
            return WishedColors.TryGetValue(request.Id, out var color)
                ? layout.Placements.Where(item => item.Furniture.Colors.Any(choice => choice.Id == color)).Aggregate(layout, (painted, item) => painted.Paint(item.Id, color))
                : layout;
        }

        /// <summary>色と「おまかせ」の希望にだけ要る小物を、置かなかった部屋。</summary>
        public static RoomLayout Undecorated(ResidentRequest request, RoomLayout granted)
        {
            return new RoomLayout(granted.Room, granted.Placements.Where(item => !AccessoriesToMatch(request).Concat(AccessoriesForMood(request)).Contains(item.Furniture.Id)), granted.Style);
        }

        /// <summary>色の希望にだけ要る小物。</summary>
        private static string[] AccessoriesToMatch(ResidentRequest request)
        {
            switch (request.Id)
            {
                case "aoi": return new[] { "rug" };
                case "mio": return new[] { "cushion" };
                case "gen": return new[] { "lamp", "cushion" };
                default: return new string[0];
            }
        }

        /// <summary>「おまかせ」の希望にだけ要る小物。どの雰囲気でもかなう数にする。</summary>
        private static string[] AccessoriesForMood(ResidentRequest request)
        {
            switch (request.Id)
            {
                case "aoi": return new[] { "cushion", "plant", "lamp" };
                case "gen": return new[] { "rug", "cushion", "plant" };
                case "haru": return new[] { "rug", "cushion" };
                case "haru-2": return new[] { "rug", "cushion", "lamp" };
                case "sota": return new[] { "rug", "cushion", "lamp" };
                case "sota-2": return new[] { "rug", "cushion", "plant", "plant", "plant" };
                case "mio-2": return new[] { "rug", "plant", "lamp", "lamp" };
                default: return new[] { "rug", "cushion", "plant" };
            }
        }

        private static RoomLayout UndecoratedStartOf(ResidentRequest previous) => Undecorated(previous, FindGrantingAll(previous));

        /// <summary>始まりの配置に、希望に要る小物を足したもの。つづきの依頼は、前の希望をすべてかなえた部屋から始まる。探すのが遅くなるので、色と「おまかせ」の希望だけに要る小物は除く。</summary>
        public static RoomLayout WithAccessoriesFor(ResidentRequest request)
        {
            var start = request.Continues == null ? InitialOf(request) : UndecoratedStartOf(Load(request.Continues.RequestId));
            return WithAccessories(start, NearCenter, NeededFor(request));
        }

        /// <summary>ほかの希望を崩さない所をさがして、「おまかせ」の希望に要る小物を足す。一緒に探すと、なかなか見つからない。</summary>
        private static RoomLayout Decorated(ResidentRequest request, RoomLayout found)
        {
            if (found == null) return null;

            var kept = request.GrantedIn(found);
            return Painted(request, AccessoriesForMood(request).Aggregate(found, (layout, id) =>
            {
                Catalog.TryGet(id, out var accessory);
                return Cells(layout).Select(near => AccessoryRules.Add(layout, accessory, near)).Where(added => added.Outcome == AddOutcome.Added)
                    .Select(added => added.Layout).First(added => kept.Except(request.GrantedIn(Painted(request, added))).All(wish => wish.Mood != null) && request.HandOverStateOf(added) == HandOverState.Ready);
            }));
        }

        /// <summary>希望に要る小物。</summary>
        public static string[] NeededFor(ResidentRequest request)
        {
            switch (request.Id)
            {
                case "haru": return new[] { "plant", "plant", "plant" };
                case "aoi": return new[] { "desk", "chair" };
                case "gen": return new[] { "shelf", "chair" };
                case "mio-2": return new[] { "desk" };
                case "sota-2": return new[] { "shelf" };
                case "haru-2": return new[] { "chair", "chair" };
                case "kaho-riku": return new[] { "desk", "chair" };
                case "tome-mao": return new[] { "desk" };
                default: return new string[0];
            }
        }

        public static RoomLayout WithAccessories(RoomLayout start, GridPoint near, params string[] ids)
        {
            return ids.Aggregate(start, (layout, id) =>
            {
                Catalog.TryGet(id, out var accessory);
                var added = AccessoryRules.Add(layout, accessory, near);
                Assert.That(added.Outcome, Is.EqualTo(AddOutcome.Added), accessory.Name);
                return added.Layout;
            });
        }

        public static IEnumerable<RoomLayout> OneMoveFrom(RoomLayout start)
        {
            return start.Placements.SelectMany(item => Cells(start)
                .SelectMany(cell => new[] { Rotation.Deg0, Rotation.Deg90, Rotation.Deg180, Rotation.Deg270 }
                    .Select(rotation => LayoutSearch.Replace(start, new PlacedFurniture(item.Id, item.Furniture, cell, rotation)))));
        }

        public static IEnumerable<GridPoint> Cells(RoomLayout layout) => new CellRect(new GridPoint(0, 0), layout.Room.Map.Width, layout.Room.Map.Depth).Cells();

        private static RoomLayout FindGranting(ResidentRequest request, IReadOnlyList<Wish> wishes, RoomLayout start, int seed)
        {
            var key = (request.Id, string.Join(",", wishes.Select(wish => wish.Id)), seed);
            if (!Found.ContainsKey(key)) Found[key] = Search(request, wishes, start, seed);
            return Found[key];
        }

        private static RoomLayout Search(ResidentRequest request, IReadOnlyList<Wish> wishes, RoomLayout start, int seed)
        {
            // いすを 2 つそろえる途中にも手がかりが無いと、なかなか見つからない
            var chair = Catalog.Furniture.First(item => item.Id == "chair");
            var table = Catalog.Furniture.First(item => item.Id == "table");
            var isHalfway = new FacingCondition(Place.Of(chair), Place.Of(table));

            int CountLeft(RoomLayout layout) => wishes.Count(wish => !wish.IsGranted(layout)) + (request.Id == "haru-2" && !isHalfway.IsMet(layout) ? 1 : 0);

            return LayoutSearch.Find(start, CountLeft, request.Continues == null ? SearchTries : FollowUpSearchTries, seed);
        }

        /// <summary>依頼の JSON をそのまま読む。</summary>
        public static string ReadRequest(string id) => ReadData($"Requests/{id}.json");

        private static string ReadData(string name, [CallerFilePath] string thisFile = "")
        {
            return File.ReadAllText(Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "Data", name));
        }
    }
}
