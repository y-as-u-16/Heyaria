using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// どの部屋を飾っているか。自由に飾る部屋と、依頼ごとの部屋を別のファイルに残し、互いに上書きしない。
    /// </summary>
    public sealed class PlaySession
    {
        // 依頼が無かった前の版と同じ名前と形なので、前に飾った部屋がそのまま続く
        private const string FreeRoomName = "room.json";

        private readonly string folder;
        private readonly FurnitureCatalog catalog;
        private readonly IReadOnlyList<RoomStyle> styles;
        private readonly PlayKeeper keeper;
        private readonly StartRooms starts;
        private readonly Dictionary<string, RoomKeeper> roomKeepers = new Dictionary<string, RoomKeeper>();
        private PlayRecord record;

        /// <param name="folder">保存する場所。</param>
        /// <param name="initials">間取りごとの最初の配置。先頭は、間取りを選べなかった前の版と同じものにする。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <param name="styles">雰囲気の一覧。</param>
        /// <param name="requests">依頼の一覧。</param>
        public PlaySession(string folder, IReadOnlyList<RoomLayout> initials, FurnitureCatalog catalog, IReadOnlyList<RoomStyle> styles, IReadOnlyList<ResidentRequest> requests)
        {
            this.folder = folder;
            this.catalog = catalog;
            this.styles = styles;
            Requests = requests;
            Rooms = initials.Select(initial => initial.Room).ToList().AsReadOnly();
            keeper = new PlayKeeper(folder);
            starts = new StartRooms(folder, initials, catalog, styles);
            IsFirstTime = keeper.IsFirstTime;
            record = keeper.Load(out var isUnreadable);
            IsRecordUnreadable = isUnreadable;
            Current = Requests.FirstOrDefault(request => request.Id == record.RequestId);
            FreeRoom = Rooms.FirstOrDefault(room => room.Id == record.FreeRoomId) ?? Rooms[0];
        }

        /// <summary>部屋か記録を保存できなかった。</summary>
        public event Action SaveFailed;

        public IReadOnlyList<ResidentRequest> Requests { get; }

        /// <summary>飾っている依頼。自由に飾っていれば null。</summary>
        public ResidentRequest Current { get; private set; }

        /// <summary>自由に飾れる間取り。</summary>
        public IReadOnlyList<Room> Rooms { get; }

        /// <summary>自由に飾るときの間取り。依頼の部屋を飾っている間は、前に自由に飾った間取り。</summary>
        public Room FreeRoom { get; private set; }

        /// <summary>飾っている部屋の、始まりの配置。つづきの依頼なら、前に引き渡した部屋になる。</summary>
        public RoomLayout StartOfCurrent => Current == null ? starts.InitialOf(FreeRoom) : starts.Of(Current);

        /// <summary>始めたときに、どの部屋を飾るかをまだ選んだことが無かったか。</summary>
        public bool IsFirstTime { get; }

        /// <summary>始めたときに、アルバムと途中の依頼の記録を読めなかったか。</summary>
        public bool IsRecordUnreadable { get; }

        public IReadOnlyList<AlbumEntry> Album => record.Album;

        public bool HasHandedOver(ResidentRequest request) => record.HasHandedOver(request.Id);

        private Progress Progress => new Progress(Requests, record.Album.Select(entry => entry.RequestId));

        /// <summary>部屋に置ける数。お礼でもらう家具は、もらった数になる。</summary>
        public int LimitOf(Furniture furniture) => Progress.LimitOf(furniture);

        /// <summary>依頼が開くまでに、あと引き渡す依頼。もう開いていれば空。</summary>
        public IReadOnlyList<ResidentRequest> WaitingFor(ResidentRequest request)
        {
            // アルバムの記録が壊れても、飾りかけの部屋には戻れるようにする
            var isStarted = HasHandedOver(request) || KeeperOf(request).HasRoom;
            return isStarted ? Array.Empty<ResidentRequest>() : Progress.WaitingFor(request);
        }

        /// <summary>まだ知らせていないお礼と、それで開いた依頼、届いたつづきの手紙を受け取る。同じものは 2 度受け取らない。</summary>
        public GiftArrival ReceiveGifts()
        {
            var givers = Requests.Where(request => HasHandedOver(request) && !record.ReceivedFrom.Contains(request.Id)).ToList();
            var letters = Requests.Where(request => request.Continues != null && !HasHandedOver(request) && !record.AnnouncedLetters.Contains(request.Id) && Progress.WaitingFor(request).Count == 0).ToList();
            if (givers.Count == 0 && letters.Count == 0) return GiftArrival.None;

            var before = new Progress(Requests, record.ReceivedFrom);
            var opened = Requests.Where(request => request.Continues == null && before.WaitingFor(request).Count > 0 && Progress.WaitingFor(request).Count == 0 && !HasHandedOver(request)).ToList();
            Save(record.Receive(givers.Select(giver => giver.Id)).AnnounceLetters(letters.Select(letter => letter.Id)));
            return new GiftArrival(givers.Where(giver => giver.Gift != null), opened, letters);
        }

        /// <summary>今の部屋の、保存してある配置を読む。無ければ最初の配置になる。</summary>
        public RoomLayout OpenCurrent(out bool isUnreadable)
        {
            return KeeperOf(Current).Load(StartOfCurrent, catalog, styles, out isUnreadable);
        }

        /// <summary>この部屋を飾っているか。</summary>
        /// <param name="request">依頼。自由に飾るなら null。</param>
        /// <param name="freeRoom">自由に飾るときの間取り。</param>
        public bool IsAt(ResidentRequest request, Room freeRoom) => request == Current && (request != null || freeRoom == FreeRoom);

        /// <summary>今の部屋を保存してから、別の部屋に移る。</summary>
        /// <param name="next">次に飾る依頼。自由に飾るなら null。</param>
        /// <param name="freeRoom">自由に飾るときの間取り。</param>
        /// <param name="layout">今の部屋の配置。</param>
        /// <param name="isUnreadable">次の部屋を保存してあるのに読めなかったか。</param>
        public RoomLayout SwitchTo(ResidentRequest next, Room freeRoom, RoomLayout layout, out bool isUnreadable)
        {
            Keep(layout);
            KeeperOf(Current).Retry();
            var isSame = IsAt(next, freeRoom);
            // 手を付けたあとは、前の部屋を引き渡し直しても始まりを変えない
            var isSettled = isSame || next == null || (KeeperOf(next).HasRoom && starts.IsSettled(next)) || starts.Settle(next);
            Current = next;
            FreeRoom = freeRoom;
            // 前の版の記録と見分けが付かないように、最初の間取りは書かない
            Save(next != null ? record.Playing(next.Id) : record.PlayingFreely(freeRoom == Rooms[0] ? null : freeRoom.Id));
            if (!isSettled) SaveFailed?.Invoke();
            if (!isSame) return OpenCurrent(out isUnreadable);

            // 保存に失敗していても、飾った部屋を古いファイルで戻さない
            isUnreadable = false;
            return layout;
        }

        /// <inheritdoc cref="SwitchTo(ResidentRequest, Room, RoomLayout, out bool)"/>
        public RoomLayout SwitchTo(ResidentRequest next, RoomLayout layout, out bool isUnreadable) => SwitchTo(next, FreeRoom, layout, out isUnreadable);

        /// <summary>変わっていれば保存する。毎フレーム呼んでよい。</summary>
        public void Keep(RoomLayout layout) => KeeperOf(Current).Keep(layout);

        /// <summary>依頼の部屋を、前に飾ったところまで読む。まだ手を付けていなければ null。</summary>
        public RoomLayout Peek(ResidentRequest request)
        {
            // 今の部屋を読み直すと、まだ保存していない変更との差が分からなくなる
            var room = request == Current ? new RoomKeeper(PathOf(request)) : KeeperOf(request);
            return room.HasRoom ? room.Load(starts.Of(request), catalog, styles, out _) : null;
        }

        /// <summary>依頼の始まりの雰囲気。</summary>
        public RoomStyle StartStyleOf(ResidentRequest request) => starts.Of(request).Style;

        /// <summary>自由に飾るこの間取りに、手を付けたことがあるか。</summary>
        public bool HasFreeRoom(Room room) => KeeperAt(FreePathOf(room)).HasRoom;

        /// <summary>部屋を引き渡し、アルバムに残す。</summary>
        /// <param name="layout">引き渡す配置。</param>
        /// <param name="date">今日。画面に出す文。</param>
        /// <param name="jpg">写真。撮れなかったら null。</param>
        /// <param name="isKept">写真も記録も残せたか。</param>
        public AlbumEntry HandOver(RoomLayout layout, string date, byte[] jpg, out bool isKept)
        {
            var photo = keeper.SavePhoto(Current.Id, jpg);
            var entry = new AlbumEntry(Current.Id, Current.Name, Current.Title, date, photo, Current.GrantedIn(layout).Select(Current.TextOf), Current.SpeechFor(layout, StartOfCurrent));
            record = record.Add(entry);
            var isRoomKept = starts.KeepHandedOver(Current, layout);
            isKept = keeper.Save(record) && photo != null && isRoomKept;
            return entry;
        }

        /// <summary>つづきの依頼なら、前の依頼。無ければ null。</summary>
        public ResidentRequest PreviousOf(ResidentRequest request) => request?.Continues == null ? null : Requests.FirstOrDefault(other => other.Id == request.Continues.RequestId);

        /// <summary>つづきの依頼の記録なら、その前に引き渡した同じ人の部屋の記録。無ければ null。</summary>
        public AlbumEntry EarlierOf(AlbumEntry entry)
        {
            var previous = PreviousOf(Requests.FirstOrDefault(request => request.Id == entry.RequestId));
            if (previous == null) return null;

            return Album.TakeWhile(other => other != entry).LastOrDefault(other => other.RequestId == previous.Id && other.Photo != null);
        }

        /// <returns>写真。使い終わったら捨てる。無ければ null。</returns>
        public Texture2D LoadPhoto(AlbumEntry entry, int width) => keeper.LoadPhoto(entry, width);

        private void Save(PlayRecord next)
        {
            record = next;
            if (!keeper.Save(record)) SaveFailed?.Invoke();
        }

        private RoomKeeper KeeperOf(ResidentRequest request) => KeeperAt(PathOf(request));

        // 保存できていない変更を、部屋を行き来しても失わないように使い回す
        private RoomKeeper KeeperAt(string path)
        {
            if (roomKeepers.TryGetValue(path, out var keeper)) return keeper;

            keeper = new RoomKeeper(path);
            keeper.Failed += () => SaveFailed?.Invoke();
            roomKeepers.Add(path, keeper);
            return keeper;
        }

        private string PathOf(ResidentRequest request) => request == null ? FreePathOf(FreeRoom) : StartRooms.RequestPath(folder, request.Id);

        private string FreePathOf(Room room) => Path.Combine(folder, room == Rooms[0] ? FreeRoomName : $"room-{room.Id}.json");
    }
}
