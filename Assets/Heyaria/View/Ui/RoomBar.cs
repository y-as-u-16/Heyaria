using System;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>画面の上（横向きでは左上）の、お題と「共有」「中から見る」「最初に戻す」、ライセンスの入口。戻す前には必ず確かめる。</summary>
    internal sealed class RoomBar
    {
        /// <summary>横向きのときに、部屋を避ける幅。お題は部屋の奥の角の外に収まるので、枠の幅より狭い。</summary>
        public const float LandscapeWidth = 140f;

        private readonly VisualElement root;
        private readonly Label themeName;
        private readonly VisualElement card;
        private readonly VisualElement actions;
        private readonly VisualElement enter;
        private readonly VisualElement leave;
        private readonly VisualElement confirmation;

        public RoomBar(VisualElement parent)
        {
            root = UiParts.Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "bar");
            card = UiParts.Add(root, new VisualElement(), "bar-theme");
            card.AddManipulator(new Clickable(() => ThemePressed?.Invoke()));
            UiParts.Add(card, new Label("お題 ›") { pickingMode = PickingMode.Ignore }, "bar-theme-label");
            themeName = UiParts.Add(card, new Label { pickingMode = PickingMode.Ignore }, "bar-theme-name");
            var buttons = UiParts.Add(root, new VisualElement { pickingMode = PickingMode.Ignore }, "bar-buttons");
            leave = UiParts.AddButton(buttons, "上から見る", () => LeaveRequested?.Invoke());
            leave.AddToClassList("bar-share");
            leave.AddToClassList(UiParts.HiddenClass);
            actions = UiParts.Add(buttons, new VisualElement { pickingMode = PickingMode.Ignore }, "bar-actions");
            UiParts.AddButton(actions, "共有", () => ShareRequested?.Invoke()).AddToClassList("bar-share");
            enter = UiParts.AddButton(actions, "中から見る", () => EnterRequested?.Invoke());
            enter.AddToClassList("bar-reset");
            var last = UiParts.Add(actions, new VisualElement { pickingMode = PickingMode.Ignore }, "bar-last");
            UiParts.AddButton(last, "最初に戻す", () => ShowConfirmation(true)).AddToClassList("bar-reset");
            UiParts.AddButton(last, "i", () => LicensesRequested?.Invoke()).AddToClassList("bar-info");
            confirmation = CreateConfirmation(parent);
        }

        /// <summary>お題を押した。</summary>
        public event Action ThemePressed;

        public event Action ShareRequested;

        /// <summary>確かめる画面で「戻す」を押した。</summary>
        public event Action ResetRequested;

        public event Action LicensesRequested;

        /// <summary>人の目線で、部屋の中から見る。</summary>
        public event Action EnterRequested;

        /// <summary>上からの視点に戻る。</summary>
        public event Action LeaveRequested;

        public void Show(Theme theme) => themeName.text = theme.Name;

        /// <summary>中から見られる雰囲気のときだけ、入口のボタンを出す。</summary>
        public void AllowEntering(bool isAllowed) => enter.EnableInClassList(UiParts.HiddenClass, !isAllowed);

        /// <summary>中から見ている間は、部屋を広く見せるために、戻るボタンだけにする。</summary>
        public void ShowInside(bool isInside)
        {
            card.EnableInClassList(UiParts.HiddenClass, isInside);
            actions.EnableInClassList(UiParts.HiddenClass, isInside);
            leave.EnableInClassList(UiParts.HiddenClass, !isInside);
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => UiParts.Arrange(root, insets, isLandscape);

        /// <summary>画面全体を覆い、答えるまでほかの操作をさせない。</summary>
        private VisualElement CreateConfirmation(VisualElement parent)
        {
            var cover = UiParts.Add(parent, new VisualElement(), "confirm", UiParts.HiddenClass);
            var dialog = UiParts.Add(cover, new VisualElement(), "confirm-dialog");
            UiParts.Add(dialog, new Label("最初の状態に戻しますか？"), "confirm-title");
            UiParts.Add(dialog, new Label("動かした家具、変えた色、\n置いた小物が、すべて元に戻ります。"), "confirm-text");
            var answers = UiParts.Add(dialog, new VisualElement(), "decor-actions");
            UiParts.AddButton(answers, "やめる", () => ShowConfirmation(false));
            UiParts.AddButton(answers, "戻す", Confirm).AddToClassList("confirm-reset");
            return cover;
        }

        private void ShowConfirmation(bool isShown) => confirmation.EnableInClassList(UiParts.HiddenClass, !isShown);

        private void Confirm()
        {
            ShowConfirmation(false);
            ResetRequested?.Invoke();
        }
    }
}
