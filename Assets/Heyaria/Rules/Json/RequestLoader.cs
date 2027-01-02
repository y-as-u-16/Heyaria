using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Heyaria.Rules
{
    /// <summary>住む人の依頼を JSON から読む。</summary>
    public static class RequestLoader
    {
        private const string EntranceName = "entrance";
        private const string WindowName = "window";
        private const string OneWindowPrefix = "window:";

        // 保存するファイルの名前に使う
        private static readonly Regex IdPattern = new Regex(@"\A[a-z0-9-]+\z");

        private static readonly IReadOnlyDictionary<string, StayKind> StayKinds = new Dictionary<string, StayKind>
        {
            ["look"] = StayKind.Look, ["sit"] = StayKind.Sit, ["sleep"] = StayKind.Sleep, ["yoga"] = StayKind.Yoga, ["dance"] = StayKind.Dance,
        };

        /// <param name="json">依頼 1 つの JSON。</param>
        /// <param name="room">依頼で飾る部屋。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <exception cref="RoomDataException">JSON が壊れているか、値がおかしい。</exception>
        public static ResidentRequest Load(string json, Room room, FurnitureCatalog catalog)
        {
            if (room == null) throw new ArgumentNullException(nameof(room));

            return Load(json, new[] { room }, catalog);
        }

        /// <param name="json">依頼 1 つの JSON。</param>
        /// <param name="rooms">選べる部屋。JSON に room が無ければ、先頭の部屋にする。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <exception cref="RoomDataException">JSON が壊れているか、値がおかしい。</exception>
        public static ResidentRequest Load(string json, IReadOnlyList<Room> rooms, FurnitureCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            var root = JsonObjectReader.Parse(json);
            return new Reader(ReadRoom(root, rooms), catalog).Read(root);
        }

        private static Room ReadRoom(JsonObjectReader root, IReadOnlyList<Room> rooms)
        {
            var id = root.OptionalText("room");
            if (id == null) return rooms[0];

            return rooms.FirstOrDefault(room => room.Id == id) ?? throw root.Error("room", $"知らない部屋の ID \"{id}\" です");
        }

        private sealed class Reader
        {
            private readonly Room room;
            private readonly FurnitureCatalog catalog;

            public Reader(Room room, FurnitureCatalog catalog)
            {
                this.room = room;
                this.catalog = catalog;
            }

            public ResidentRequest Read(JsonObjectReader root)
            {
                root.RejectUnknown("id", "name", "title", "letter", "wishes", "greeting", "greetingForAll", "remarks", "closing", "gift", "opensAfter", "continues", "room", "residents", "stays", "style");
                var id = root.Text("id");
                if (!IdPattern.IsMatch(id)) throw root.Error("id", "小文字の英数字と - だけで書いてください");

                var name = root.Text("name");
                var title = root.Text("title");
                var letter = root.Text("letter");
                var wishes = root.Objects("wishes").Select(ReadWish).ToList();
                var greeting = root.Text("greeting");
                var greetingForAll = root.Text("greetingForAll");
                var remarks = ReadLines(root.OptionalObjects("remarks"));
                var closing = root.Text("closing");
                var gift = root.Has("gift") ? ReadGift(root.Object("gift")) : null;
                var opensAfter = root.OptionalRows("opensAfter");
                var residents = root.OptionalObjects("residents").Select(ReadResident).ToList();
                var stays = root.OptionalObjects("stays").Select(ReadStay).ToList();
                var continues = root.Has("continues") ? ReadFollowUp(root.Object("continues")) : null;
                var styleId = root.OptionalText("style");
                return root.Build(() => new ResidentRequest(id, name, title, letter, wishes, greeting, greetingForAll, remarks, closing, gift, opensAfter, continues, room, residents, stays, styleId));
            }

            private static Resident ReadResident(JsonObjectReader item)
            {
                item.RejectUnknown("name", "happyGreeting");
                return new Resident(item.Text("name"), item.Text("happyGreeting"));
            }

            private StayWish ReadStay(JsonObjectReader item)
            {
                item.RejectUnknown("do", "at", "wish", "who", "say");
                var name = item.Text("do");
                if (!StayKinds.TryGetValue(name, out var kind)) throw item.Error("do", $"{string.Join("、", StayKinds.Keys)} のどれかにしてください");

                var needsFurniture = kind == StayKind.Sit || kind == StayKind.Sleep;
                if (needsFurniture != item.Has("at") && kind != StayKind.Look) throw item.Error("at", needsFurniture ? "座るか眠る家具の ID を書いてください" : "空いた床で過ごすので、書かないでください");

                return new StayWish(kind, item.Has("at") ? ReadFurniture(item, "at") : null, item.OptionalText("wish"), item.OptionalText("who"), item.Text("say"));
            }

            private Gift ReadGift(JsonObjectReader item)
            {
                item.RejectUnknown("furniture", "say");
                var furniture = ReadFurniture(item);
                var words = item.Text("say");
                return item.Build(() => new Gift(furniture, words));
            }

            private FollowUp ReadFollowUp(JsonObjectReader item)
            {
                item.RejectUnknown("request", "memories");
                return new FollowUp(item.Text("request"), item.Objects("memories").Select(ReadMemory).ToList());
            }

            private Memory ReadMemory(JsonObjectReader item)
            {
                item.RejectUnknown("furniture", "is", "say");
                var furniture = ReadFurniture(item);
                var state = item.Text("is");
                if (state != "kept" && state != "moved") throw item.Error("is", "kept か moved にしてください");

                var words = item.Text("say");
                return item.Build(() => new Memory(furniture, state == "kept", words));
            }

            private Furniture ReadFurniture(JsonObjectReader item, string field = "furniture")
            {
                var id = item.Text(field);
                return catalog.TryGet(id, out var furniture) ? furniture : throw item.Error(field, $"知らない家具 ID \"{id}\" です");
            }

            private Wish ReadWish(JsonObjectReader item)
            {
                item.RejectUnknown("id", "text", "hint", "required", "conditions", "thanks", "from", "mood");
                var id = item.Text("id");
                var text = item.Text("text");
                var hint = item.Text("hint");
                var isRequired = item.Flag("required");
                var conditions = item.Objects("conditions").Select(ReadCondition).ToList();
                var thanks = ReadLines(item.Objects("thanks"));
                var from = item.OptionalText("from");
                var mood = item.Has("mood") ? ReadMood(item.Object("mood")) : null;
                return item.Build(() => new Wish(id, text, hint, isRequired, conditions, thanks, from, mood));
            }

            private static Mood ReadMood(JsonObjectReader item)
            {
                item.RejectUnknown("invite", "unmet");
                return new Mood(item.Text("invite"), item.Text("unmet"));
            }

            private SpeechLines ReadLines(IEnumerable<JsonObjectReader> items)
            {
                return new SpeechLines(items.Select(ReadLine).ToList());
            }

            private (IReadOnlyList<Condition> When, string Say) ReadLine(JsonObjectReader item)
            {
                item.RejectUnknown("when", "say");
                return (item.OptionalObjects("when").Select(ReadCondition).ToList(), item.Text("say"));
            }

            private Condition ReadCondition(JsonObjectReader item)
            {
                switch (item.Text("kind"))
                {
                    case "near":
                        item.RejectUnknown("kind", "what", "to", "within", "count");
                        return new NearCondition(ReadPlace(item, "what"), ReadPlace(item, "to"), AtLeast(item, "within", 0), ReadCount(item));
                    case "far":
                        item.RejectUnknown("kind", "what", "from", "atLeast");
                        return new FarCondition(ReadPlace(item, "what"), ReadPlace(item, "from"), AtLeast(item, "atLeast", 1));
                    case "sees":
                    case "hidden":
                        item.RejectUnknown("kind", "from", "to");
                        return new ViewCondition(ReadPlace(item, "from"), ReadPlace(item, "to"), item.Text("kind") == "sees");
                    case "open":
                        item.RejectUnknown("kind", "width", "depth", "touching");
                        return new OpenFloorCondition(AtLeast(item, "width", 1), AtLeast(item, "depth", 1), item.Has("touching") ? ReadPlace(item, "touching") : null);
                    case "faces":
                        item.RejectUnknown("kind", "who", "to", "count");
                        return new FacingCondition(ReadPlace(item, "who"), ReadPlace(item, "to"), ReadCount(item));
                    case "colored":
                        item.RejectUnknown("kind", "color", "count");
                        return new ColoredCondition(ReadColor(item), ReadCount(item));
                    case "matching":
                        item.RejectUnknown("kind", "furniture");
                        return new MatchingCondition(ReadColorful(item, 2));
                    case "palette":
                        item.RejectUnknown("kind", "furniture", "atMost", "needs");
                        return ReadPalette(item);
                    case "has":
                        item.RejectUnknown("kind", "what", "count");
                        return new HasCondition(ReadFurniture(item, "what"), ReadCount(item));
                    case "style":
                        item.RejectUnknown("kind", "style");
                        return new StyleCondition(item.Text("style"));
                    case "any":
                        item.RejectUnknown("kind", "of", "atLeast");
                        return ReadAny(item);
                    default:
                        throw item.Error("kind", "near、far、sees、hidden、open、faces、colored、matching、palette、has、style、any のどれかにしてください");
                }
            }

            private AnyCondition ReadAny(JsonObjectReader item)
            {
                var choices = item.Objects("of").Select(ReadCondition).ToList();
                var atLeast = AtLeast(item, "atLeast", 1);
                if (atLeast >= choices.Count) throw item.Error("atLeast", $"選べるように、of の数（{choices.Count}）より少なくしてください（今の値: {atLeast}）");

                return new AnyCondition(choices, atLeast);
            }

            private Place ReadPlace(JsonObjectReader item, string field)
            {
                var name = item.Text(field);
                if (name == EntranceName) return Place.Entrance;
                if (name == WindowName) return Place.AnyWindow;
                if (name.StartsWith(OneWindowPrefix, StringComparison.Ordinal))
                {
                    var goal = room.Goals.FirstOrDefault(candidate => candidate.Id == name.Substring(OneWindowPrefix.Length));
                    return goal != null ? Place.Window(goal) : throw item.Error(field, $"部屋 \"{room.Id}\" に無い窓です（今の値: {name}）");
                }

                return catalog.TryGet(name, out var furniture) ? Place.Of(furniture) : throw item.Error(field, $"entrance、window、window:<窓の ID>、家具の ID のどれかにしてください（今の値: {name}）");
            }

            private FurnitureColor ReadColor(JsonObjectReader item)
            {
                var id = item.Text("color");
                return catalog.Furniture.SelectMany(furniture => furniture.Colors).FirstOrDefault(color => color.Id == id) ?? throw item.Error("color", $"家具に選べない色です（今の値: {id}）");
            }

            private IReadOnlyList<Furniture> ReadColorful(JsonObjectReader item, int fewest)
            {
                var ids = item.Rows("furniture");
                if (ids.Distinct().Count() != ids.Count || ids.Count < fewest) throw item.Error("furniture", $"ちがう家具を {fewest} 種類以上書いてください");

                return ids.Select(id => catalog.TryGet(id, out var furniture) && furniture.Colors.Count > 0 ? furniture : throw item.Error("furniture", $"色を選べる家具ではありません（今の値: {id}）")).ToList();
            }

            private PaletteCondition ReadPalette(JsonObjectReader item)
            {
                var kinds = ReadColorful(item, 1);
                var atMost = AtLeast(item, "atMost", 1);
                if (!item.Has("needs")) return new PaletteCondition(kinds, atMost);

                var id = item.Text("needs");
                var needed = kinds.FirstOrDefault(kind => kind.Id == id) ?? throw item.Error("needs", $"furniture に並べた家具から選んでください（今の値: {id}）");
                return new PaletteCondition(kinds, atMost, needed);
            }

            private static int ReadCount(JsonObjectReader item) => item.Has("count") ? AtLeast(item, "count", 1) : 1;

            private static int AtLeast(JsonObjectReader item, string field, int minimum)
            {
                var value = item.Integer(field);
                return value >= minimum && value <= RoomMap.MaxSize ? value : throw item.Error(field, $"{minimum} 以上 {RoomMap.MaxSize} 以下にしてください（今の値: {value}）");
            }
        }
    }
}
