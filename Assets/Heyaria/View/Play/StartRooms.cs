using System.Collections.Generic;
using System.IO;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>
    /// 依頼ごとの、始まりの配置。つづきの依頼は、前に引き渡した部屋から始まる。
    /// 引き渡したあとに前の部屋を飾り直しても変わらないように、写しを別のファイルに残す。
    /// </summary>
    internal sealed class StartRooms
    {
        private readonly string folder;
        private readonly RoomLayout initial;
        private readonly FurnitureCatalog catalog;
        private readonly IReadOnlyList<RoomStyle> styles;

        /// <param name="folder">保存する場所。</param>
        /// <param name="initial">部屋の最初の配置。</param>
        /// <param name="catalog">家具の一覧。</param>
        /// <param name="styles">雰囲気の一覧。</param>
        public StartRooms(string folder, RoomLayout initial, FurnitureCatalog catalog, IReadOnlyList<RoomStyle> styles)
        {
            this.folder = folder;
            this.initial = initial;
            this.catalog = catalog;
            this.styles = styles;
        }

        /// <summary>引き渡した部屋の写しを残す。</summary>
        /// <returns>残せたか。</returns>
        public bool KeepHandedOver(ResidentRequest request, RoomLayout layout) => Write(HandedOverPath(request.Id), layout);

        /// <summary>つづきの依頼の始まりを、今の前の部屋に決める。飾り始める前に呼ぶ。</summary>
        /// <returns>残せたか。</returns>
        public bool Settle(ResidentRequest request) => request.Continues == null || Write(StartPath(request.Id), PreviousOf(request.Continues));

        /// <summary>始まりを決めてあるか。つづきの依頼でなければ、いつも決まっている。</summary>
        public bool IsSettled(ResidentRequest request) => request.Continues == null || File.Exists(StartPath(request.Id));

        /// <param name="request">依頼。自由に飾るなら null。</param>
        public RoomLayout Of(ResidentRequest request)
        {
            if (request?.Continues == null) return initial;

            return TryRead(StartPath(request.Id)) ?? PreviousOf(request.Continues);
        }

        private RoomLayout PreviousOf(FollowUp continues)
        {
            // 写しを残していなかった前の版で引き渡した部屋は、飾っていた続きから始める
            return TryRead(HandedOverPath(continues.RequestId)) ?? TryRead(RequestPath(folder, continues.RequestId)) ?? initial;
        }

        private RoomLayout TryRead(string path)
        {
            var keeper = new RoomKeeper(path);
            if (!keeper.HasRoom) return null;

            var layout = keeper.Load(initial, catalog, styles, out var isUnreadable);
            return isUnreadable ? null : layout;
        }

        private static bool Write(string path, RoomLayout layout)
        {
            var isWritten = true;
            var keeper = new RoomKeeper(path);
            keeper.Failed += () => isWritten = false;
            keeper.Keep(layout);
            return isWritten;
        }

        /// <summary>依頼の、飾っている途中の部屋を残すファイル。</summary>
        public static string RequestPath(string folder, string requestId) => Path.Combine(folder, $"request-{requestId}.json");

        private string HandedOverPath(string requestId) => Path.Combine(folder, $"handed-{requestId}.json");

        private string StartPath(string requestId) => Path.Combine(folder, $"start-{requestId}.json");
    }
}
