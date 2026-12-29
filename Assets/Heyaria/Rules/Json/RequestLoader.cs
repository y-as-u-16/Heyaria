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

        /// <param name="json">依頼 1 つの JSON。</param>
        /// <param name="room">依頼で飾る部屋。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <exception cref="RoomDataException">JSON が壊れているか、値がおかしい。</exception>
        public static ResidentRequest Load(string json, Room room, FurnitureCatalog catalog)
        {
            if (room == null) throw new ArgumentNullException(nameof(room));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));

            return new Reader(room, catalog).Read(JsonObjectReader.Parse(json));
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
                root.RejectUnknown("id", "name", "title", "letter", "wishes", "greeting", "greetingForAll", "remarks", "closing", "gift", "opensAfter");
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
                return root.Build(() => new ResidentRequest(id, name, title, letter, wishes, greeting, greetingForAll, remarks, closing, gift, opensAfter));
            }

            private Gift ReadGift(JsonObjectReader item)
            {
                item.RejectUnknown("furniture", "say");
                var id = item.Text("furniture");
                if (!catalog.TryGet(id, out var furniture)) throw item.Error("furniture", $"知らない家具 ID \"{id}\" です");

                var words = item.Text("say");
                return item.Build(() => new Gift(furniture, words));
            }

            private Wish ReadWish(JsonObjectReader item)
            {
                item.RejectUnknown("id", "text", "hint", "required", "conditions", "thanks");
                var id = item.Text("id");
                var text = item.Text("text");
                var hint = item.Text("hint");
                var isRequired = item.Flag("required");
                var conditions = item.Objects("conditions").Select(ReadCondition).ToList();
                var thanks = ReadLines(item.Objects("thanks"));
                return item.Build(() => new Wish(id, text, hint, isRequired, conditions, thanks));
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
                        return new NearCondition(ReadPlace(item, "what"), ReadPlace(item, "to"), AtLeast(item, "within", 0), item.Has("count") ? AtLeast(item, "count", 1) : 1);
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
                        item.RejectUnknown("kind", "who", "to");
                        return new FacingCondition(ReadPlace(item, "who"), ReadPlace(item, "to"));
                    default:
                        throw item.Error("kind", "near、far、sees、hidden、open、faces のどれかにしてください");
                }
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

            private static int AtLeast(JsonObjectReader item, string field, int minimum)
            {
                var value = item.Integer(field);
                return value >= minimum && value <= RoomMap.MaxSize ? value : throw item.Error(field, $"{minimum} 以上 {RoomMap.MaxSize} 以下にしてください（今の値: {value}）");
            }
        }
    }
}
