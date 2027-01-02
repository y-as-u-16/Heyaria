using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Heyaria.Rules
{
    /// <summary>引き渡した部屋 1 つの記録。あとで依頼の文が変わっても、そのときのまま読めるように文で持つ。</summary>
    public sealed class AlbumEntry
    {
        // 保存したデータが書き換わっていても、別の場所のファイルを開かない
        private static readonly Regex PhotoPattern = new Regex(@"\A[a-z0-9-]+\.jpg\z");

        /// <param name="requestId">依頼の ID。</param>
        /// <param name="name">住む人の名前。</param>
        /// <param name="title">どんな部屋の依頼か。</param>
        /// <param name="date">引き渡した日。画面に出す文。</param>
        /// <param name="photo">写真のファイル名。残せなかったら null。</param>
        /// <param name="grantedWishes">かなえた希望の文。</param>
        /// <param name="speech">住む人のセリフ。</param>
        public AlbumEntry(string requestId, string name, string title, string date, string photo, IEnumerable<string> grantedWishes, IEnumerable<string> speech)
        {
            if (photo != null && !PhotoPattern.IsMatch(photo)) throw new RoomDataException($"写真のファイル名がおかしいです（今の値: {photo}）", "photo");

            RequestId = requestId;
            Name = name;
            Title = title;
            Date = date;
            Photo = photo;
            GrantedWishes = grantedWishes.ToList().AsReadOnly();
            Speech = speech.ToList().AsReadOnly();
        }

        public string RequestId { get; }

        public string Name { get; }

        public string Title { get; }

        public string Date { get; }

        public string Photo { get; }

        public IReadOnlyList<string> GrantedWishes { get; }

        public IReadOnlyList<string> Speech { get; }
    }

    /// <summary>どの部屋を飾っている途中かと、引き渡した部屋のアルバム。</summary>
    public sealed class PlayRecord
    {
        private const int Version = 1;

        private PlayRecord(string requestId, string freeRoomId, IEnumerable<AlbumEntry> album, IEnumerable<string> receivedFrom, IEnumerable<string> letters)
        {
            RequestId = requestId;
            FreeRoomId = freeRoomId;
            Album = album.ToList().AsReadOnly();
            ReceivedFrom = receivedFrom.Distinct().ToList().AsReadOnly();
            AnnouncedLetters = letters.Distinct().ToList().AsReadOnly();
        }

        /// <summary>自由に飾っていて、まだ何も引き渡していない。</summary>
        public static PlayRecord Empty { get; } = new PlayRecord(null, null, Enumerable.Empty<AlbumEntry>(), Enumerable.Empty<string>(), Enumerable.Empty<string>());

        /// <summary>飾っている依頼の ID。自由に飾っていれば null。</summary>
        public string RequestId { get; }

        /// <summary>自由に飾る間取りの ID。間取りを選べなかった前の版の記録と、最初の間取りでは null。</summary>
        public string FreeRoomId { get; }

        /// <summary>引き渡した順。</summary>
        public IReadOnlyList<AlbumEntry> Album { get; }

        /// <summary>お礼が届いたことを、もう知らせた依頼の ID。使える家具は、これでなく <see cref="Album"/> から決める。</summary>
        public IReadOnlyList<string> ReceivedFrom { get; }

        /// <summary>届いたことを、もう知らせたつづきの依頼の ID。</summary>
        public IReadOnlyList<string> AnnouncedLetters { get; }

        public PlayRecord Playing(string requestId) => new PlayRecord(requestId, FreeRoomId, Album, ReceivedFrom, AnnouncedLetters);

        /// <param name="freeRoomId">間取りの ID。最初の間取りなら null。</param>
        public PlayRecord PlayingFreely(string freeRoomId) => new PlayRecord(null, freeRoomId, Album, ReceivedFrom, AnnouncedLetters);

        public PlayRecord Receive(IEnumerable<string> requestIds) => new PlayRecord(RequestId, FreeRoomId, Album, ReceivedFrom.Concat(requestIds), AnnouncedLetters);

        public PlayRecord AnnounceLetters(IEnumerable<string> requestIds) => new PlayRecord(RequestId, FreeRoomId, Album, ReceivedFrom, AnnouncedLetters.Concat(requestIds));

        /// <summary>引き渡しを足す。写真を残せたら、同じ日の同じ依頼の、写真を残せなかった記録は消す（やり直しで二重に並ばないようにする）。</summary>
        public PlayRecord Add(AlbumEntry entry)
        {
            var kept = Album.Where(old => entry.Photo == null || old.Photo != null || old.RequestId != entry.RequestId || old.Date != entry.Date);
            return new PlayRecord(RequestId, FreeRoomId, kept.Append(entry), ReceivedFrom, AnnouncedLetters);
        }

        public bool HasHandedOver(string requestId) => Album.Any(entry => entry.RequestId == requestId);

        public string ToJson()
        {
            var root = new JObject { ["version"] = Version, ["album"] = new JArray(Album.Select(ToJson)) };
            if (RequestId != null) root["request"] = RequestId;
            if (FreeRoomId != null) root["freeRoom"] = FreeRoomId;
            if (ReceivedFrom.Count > 0) root["received"] = new JArray(ReceivedFrom);
            if (AnnouncedLetters.Count > 0) root["letters"] = new JArray(AnnouncedLetters);
            return root.ToString(Formatting.None);
        }

        /// <exception cref="RoomDataException">壊れているか、読めない版。</exception>
        public static PlayRecord FromJson(string json)
        {
            var root = JsonObjectReader.Parse(json);
            var version = root.Integer("version");
            if (version != Version) throw root.Error("version", $"読めるのは版 {Version} だけです（今の値: {version}）");

            return new PlayRecord(root.OptionalText("request"), root.OptionalText("freeRoom"), root.Objects("album").Select(Read).ToList(), root.OptionalRows("received"), root.OptionalRows("letters"));
        }

        private static JObject ToJson(AlbumEntry entry)
        {
            var json = new JObject
            {
                ["request"] = entry.RequestId,
                ["name"] = entry.Name,
                ["title"] = entry.Title,
                ["date"] = entry.Date,
                ["wishes"] = new JArray(entry.GrantedWishes),
                ["speech"] = new JArray(entry.Speech),
            };
            if (entry.Photo != null) json["photo"] = entry.Photo;
            return json;
        }

        private static AlbumEntry Read(JsonObjectReader item)
        {
            var requestId = item.Text("request");
            var name = item.Text("name");
            var title = item.Text("title");
            var date = item.Text("date");
            var photo = item.OptionalText("photo");
            var wishes = item.Rows("wishes");
            var speech = item.Rows("speech");
            return item.Build(() => new AlbumEntry(requestId, name, title, date, photo, wishes, speech));
        }
    }
}
