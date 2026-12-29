using System;
using System.Collections.Generic;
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
        public RequestStatus(ResidentRequest request, int? granted, bool isHandedOver)
        {
            Request = request;
            Granted = granted;
            IsHandedOver = isHandedOver;
        }

        public ResidentRequest Request { get; }

        public int? Granted { get; }

        public bool IsHandedOver { get; }
    }

    /// <summary>だれの部屋を飾るかを選ぶ画面。</summary>
    internal sealed class HomePage
    {
        private readonly CoverPage page;

        public HomePage(VisualElement parent) => page = new CoverPage(parent, "home", Hide);

        public event Action<ResidentRequest> RequestPicked;

        public event Action FreePicked;

        public event Action AlbumPicked;

        /// <param name="statuses">依頼の一覧。</param>
        /// <param name="albumCount">アルバムの枚数。</param>
        /// <param name="hasFreeRoom">自由に飾る部屋に、手を付けたことがあるか。</param>
        /// <param name="canClose">選ばずに閉じられるか。</param>
        /// <param name="notice">先に知らせること。無ければ空。</param>
        public void Show(IEnumerable<RequestStatus> statuses, int albumCount, bool hasFreeRoom, bool canClose, string notice)
        {
            page.Body.Clear();
            if (notice.Length > 0) UiParts.Add(page.Body, new Label(notice), "page-notice");
            UiParts.Add(page.Body, new Label("住む人の希望をかなえて、部屋を引き渡しましょう。時間の制限はありません。"), "page-text");
            foreach (var status in statuses) AddRequest(status);
            AddCard("free", "自由に飾る", "依頼なしで、好きなように飾る", hasFreeRoom ? "つづきから" : null, () => FreePicked?.Invoke()).AddToClassList("home-free");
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
            var badge = status.IsHandedOver ? "引き渡しずみ" : status.Granted == null ? null : $"とちゅう {status.Granted} / {request.Wishes.Count}";
            var card = AddCard(request.Id, request.Name, request.Title, badge, () => RequestPicked?.Invoke(request));
            card.EnableInClassList("done", status.IsHandedOver);
        }

        private VisualElement AddCard(string name, string title, string text, string badge, Action onClick)
        {
            var card = UiParts.Add(page.Body, new VisualElement { name = name }, "home-card");
            card.AddManipulator(new Clickable(onClick));
            var top = UiParts.Add(card, new VisualElement { pickingMode = PickingMode.Ignore }, "home-top");
            UiParts.Add(top, new Label(title) { pickingMode = PickingMode.Ignore }, "home-name");
            if (badge != null) UiParts.Add(top, new Label(badge) { pickingMode = PickingMode.Ignore }, "home-badge");
            UiParts.Add(card, new Label(text) { pickingMode = PickingMode.Ignore }, "home-text");
            return card;
        }
    }
}
