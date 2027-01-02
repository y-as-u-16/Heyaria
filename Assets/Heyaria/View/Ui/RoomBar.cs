using System;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>
    /// 画面の上（横向きでは左上）の、よく使うボタン。自由に飾るときはお題と「共有」、依頼では希望の一覧と「引き渡す」「雰囲気」を出す。
    /// </summary>
    internal sealed class RoomBar
    {
        private const float FreeLandscapeWidth = 140f;
        private const float RequestLandscapeWidth = 226f;

        private readonly VisualElement root;
        private readonly Label themeName;
        private readonly VisualElement card;
        private readonly VisualElement actions;
        private readonly VisualElement share;
        private readonly VisualElement handOver;
        private readonly VisualElement enter;
        private readonly VisualElement styles;
        private readonly VisualElement leave;
        private bool hasRequest;
        private bool isInside;

        public RoomBar(VisualElement parent)
        {
            root = UiParts.Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "bar");
            card = UiParts.Add(root, new VisualElement(), "bar-theme");
            card.AddManipulator(new Clickable(() => StylePressed?.Invoke()));
            UiParts.Add(card, new Label("お題 ›") { pickingMode = PickingMode.Ignore }, "bar-theme-label");
            themeName = UiParts.Add(card, new Label { pickingMode = PickingMode.Ignore }, "bar-theme-name");
            WishArea = UiParts.Add(root, new VisualElement { pickingMode = PickingMode.Ignore }, "bar-wishes", UiParts.HiddenClass);
            var buttons = UiParts.Add(root, new VisualElement { pickingMode = PickingMode.Ignore }, "bar-buttons");
            leave = UiParts.AddButton(buttons, "上から見る", () => LeaveRequested?.Invoke());
            leave.AddToClassList("bar-main");
            leave.AddToClassList(UiParts.HiddenClass);
            actions = UiParts.Add(buttons, new VisualElement { pickingMode = PickingMode.Ignore }, "bar-actions");
            share = UiParts.AddButton(actions, "共有", () => ShareRequested?.Invoke());
            share.AddToClassList("bar-main");
            handOver = UiParts.AddButton(actions, "引き渡す", () => HandOverRequested?.Invoke());
            handOver.AddToClassList("bar-main");
            handOver.AddToClassList(UiParts.HiddenClass);
            enter = UiParts.AddButton(actions, "中から見る", () => EnterRequested?.Invoke());
            enter.AddToClassList("bar-other");
            styles = UiParts.AddButton(actions, "雰囲気", () => StylePressed?.Invoke());
            styles.AddToClassList("bar-other");
            styles.AddToClassList(UiParts.HiddenClass);
            UiParts.AddButton(actions, "メニュー", () => MenuRequested?.Invoke()).AddToClassList("bar-other");
        }

        /// <summary>お題か「雰囲気」を押した。</summary>
        public event Action StylePressed;

        public event Action ShareRequested;

        /// <summary>まだ引き渡せないときも知らせる。</summary>
        public event Action HandOverRequested;

        public event Action MenuRequested;

        /// <summary>人の目線で、部屋の中から見る。</summary>
        public event Action EnterRequested;

        /// <summary>上からの視点に戻る。</summary>
        public event Action LeaveRequested;

        /// <summary>希望の一覧を入れる所。</summary>
        public VisualElement WishArea { get; }

        /// <summary>横向きのときに、部屋を避ける幅。お題は部屋の奥の角の外に収まるので、枠の幅より狭い。</summary>
        public float LandscapeWidth => hasRequest ? RequestLandscapeWidth : FreeLandscapeWidth;

        public void Show(Theme theme) => themeName.text = theme.Name;

        /// <summary>依頼の部屋か、自由に飾る部屋かに合わせて、出すものを変える。</summary>
        public void ShowRequest(bool isRequest)
        {
            hasRequest = isRequest;
            root.EnableInClassList("requested", isRequest);
            share.EnableInClassList(UiParts.HiddenClass, isRequest);
            handOver.EnableInClassList(UiParts.HiddenClass, !isRequest);
            styles.EnableInClassList(UiParts.HiddenClass, !isRequest);
            ShowCards();
        }

        /// <summary>引き渡せるようになったら、ボタンの色で知らせる。</summary>
        public void ShowReady(bool isReady) => handOver.EnableInClassList("waiting", !isReady);

        /// <summary>中から見られる雰囲気のときだけ、入口のボタンを出す。</summary>
        public void AllowEntering(bool isAllowed) => enter.EnableInClassList(UiParts.HiddenClass, !isAllowed);

        /// <summary>中から見ている間は、部屋を広く見せるために、戻るボタンだけにする。</summary>
        public void ShowInside(bool isShownInside)
        {
            isInside = isShownInside;
            actions.EnableInClassList(UiParts.HiddenClass, isInside);
            leave.EnableInClassList(UiParts.HiddenClass, !isInside);
            ShowCards();
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => UiParts.Arrange(root, insets, isLandscape);

        private void ShowCards()
        {
            card.EnableInClassList(UiParts.HiddenClass, isInside || hasRequest);
            WishArea.EnableInClassList(UiParts.HiddenClass, isInside || !hasRequest);
        }
    }
}
