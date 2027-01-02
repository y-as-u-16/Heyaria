using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>依頼 1 つの、選ぶ画面での見せ方。</summary>
    internal readonly struct RequestStatus
    {
        /// <param name="request">依頼。</param>
        /// <param name="granted">途中の部屋で、かなっている希望の数。まだ始めていなければ null。</param>
        /// <param name="isHandedOver">引き渡したことがあるか。</param>
        /// <param name="waitingFor">開くまでに、あと引き渡す依頼。もう開いていれば空。</param>
        /// <param name="isGiftOwned">お礼と同じ家具を、もう持っているか。</param>
        public RequestStatus(ResidentRequest request, int? granted, bool isHandedOver, IReadOnlyList<ResidentRequest> waitingFor, bool isGiftOwned)
        {
            Request = request;
            Granted = granted;
            IsHandedOver = isHandedOver;
            WaitingFor = waitingFor;
            IsGiftOwned = isGiftOwned;
        }

        public ResidentRequest Request { get; }

        public int? Granted { get; }

        public bool IsHandedOver { get; }

        public IReadOnlyList<ResidentRequest> WaitingFor { get; }

        public bool IsGiftOwned { get; }
    }

    /// <summary>だれの部屋を飾るかを選ぶ画面。</summary>
    internal sealed class HomePage
    {
        private readonly CoverPage page;

        public HomePage(VisualElement parent) => page = new CoverPage(parent, "home", Hide);

        public event Action<ResidentRequest> RequestPicked;

        /// <summary>自由に飾るほうを選んだ。引数は間取り。</summary>
        public event Action<Room> FreePicked;

        public event Action AlbumPicked;

        /// <param name="statuses">依頼の一覧。</param>
        /// <param name="albumCount">アルバムの枚数。</param>
        /// <param name="freeRooms">自由に飾れる間取りと、手を付けたことがあるか。</param>
        /// <param name="canClose">選ばずに閉じられるか。</param>
        /// <param name="notice">先に知らせる困りごと。無ければ空。</param>
        /// <param name="arrival">届いたお礼と、開いた依頼。</param>
        public void Show(IEnumerable<RequestStatus> statuses, int albumCount, IEnumerable<(Room Room, bool IsStarted)> freeRooms, bool canClose, string notice, GiftArrival arrival)
        {
            page.Body.Clear();
            if (notice.Length > 0) UiParts.AddProse(page.Body, notice, "page-notice");
            GiftNews.AddTo(page.Body, arrival);
            UiParts.AddProse(page.Body, "住む人の希望をかなえて、部屋を引き渡しましょう。時間の制限はありません。", "page-text");
            foreach (var status in statuses) AddRequest(status);
            foreach (var (room, isStarted) in freeRooms) AddFree(room, isStarted);
            if (albumCount > 0) UiParts.AddButton(page.Body, $"アルバム（{albumCount}）", () => AlbumPicked?.Invoke()).AddToClassList("page-button");
            page.Show("だれの部屋をつくる？", canClose);
        }

        public void Hide() => page.Hide();

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => page.Arrange(insets, isLandscape);

        private void AddRequest(RequestStatus status)
        {
            var request = status.Request;
            var isOpen = status.WaitingFor.Count == 0;
            var badge = status.IsHandedOver ? "引き渡しずみ" : status.Granted != null ? $"とちゅう {status.Granted} / {request.Wishes.Count}" : request.Continues != null ? "つづきの手紙" : null;
            var card = AddCard(request.Id, request.Name, request.Title, badge, isOpen ? () => RequestPicked?.Invoke(request) : (Action)null);
            card.EnableInClassList("done", status.IsHandedOver);
            card.EnableInClassList("locked", !isOpen);
            card.EnableInClassList("follow-up", request.Continues != null);
            if (request.Gift != null) AddLine(card, GiftTextOf(status));
            if (!isOpen) AddLine(card, $"{string.Join("と", status.WaitingFor.Select(other => other.Name))}に引き渡すと開きます").AddToClassList("home-lock");
        }

        private void AddFree(Room room, bool isStarted)
        {
            AddCard($"free-{room.Id}", $"自由に飾る　{room.Name}", $"依頼なしで、好きなように飾る。窓が {room.Goals.Count} つの間取り", isStarted ? "つづきから" : null, () => FreePicked?.Invoke(room)).AddToClassList("home-free");
        }

        private static string GiftTextOf(RequestStatus status)
        {
            var name = status.Request.Gift.Furniture.Name;
            if (status.IsHandedOver) return $"もらったお礼: {name}";
            return status.IsGiftOwned ? $"お礼: もう 1 つの{name}" : $"お礼: {name}";
        }

        private static Label AddLine(VisualElement card, string text) => UiParts.Add(card, new Label(text) { pickingMode = PickingMode.Ignore }, "home-gift");

        /// <param name="onClick">押したとき。押せないなら null。</param>
        private VisualElement AddCard(string name, string title, string text, string badge, Action onClick)
        {
            var card = UiParts.Add(page.Body, new VisualElement { name = name }, "home-card");
            if (onClick != null) card.AddManipulator(new Clickable(onClick));
            var top = UiParts.Add(card, new VisualElement { pickingMode = PickingMode.Ignore }, "home-top");
            UiParts.Add(top, new Label(title) { pickingMode = PickingMode.Ignore }, "home-name");
            if (badge != null) UiParts.Add(top, new Label(badge) { pickingMode = PickingMode.Ignore }, "home-badge");
            UiParts.Add(card, new Label(text) { pickingMode = PickingMode.Ignore }, "home-text");
            return card;
        }
    }
}
