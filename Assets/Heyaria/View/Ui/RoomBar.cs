using System;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>画面の上（横向きでは左上）の、お題と「共有」「最初に戻す」、ライセンスの入口。戻す前には必ず確かめる。</summary>
    internal sealed class RoomBar
    {
        /// <summary>横向きのときに、部屋を避ける幅。お題は部屋の奥の角の外に収まるので、枠の幅より狭い。</summary>
        public const float LandscapeWidth = 140f;

        private readonly VisualElement root;
        private readonly Label themeName;
        private readonly VisualElement confirmation;

        public RoomBar(VisualElement parent)
        {
            root = UiParts.Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "bar");
            var card = UiParts.Add(root, new VisualElement(), "bar-theme");
            card.AddManipulator(new Clickable(() => ThemePressed?.Invoke()));
            UiParts.Add(card, new Label("お題 ›") { pickingMode = PickingMode.Ignore }, "bar-theme-label");
            themeName = UiParts.Add(card, new Label { pickingMode = PickingMode.Ignore }, "bar-theme-name");
            var buttons = UiParts.Add(root, new VisualElement { pickingMode = PickingMode.Ignore }, "bar-buttons");
            UiParts.AddButton(buttons, "共有", () => ShareRequested?.Invoke()).AddToClassList("bar-share");
            UiParts.AddButton(buttons, "最初に戻す", () => ShowConfirmation(true)).AddToClassList("bar-reset");
            UiParts.AddButton(buttons, "i", () => LicensesRequested?.Invoke()).AddToClassList("bar-info");
            confirmation = CreateConfirmation(parent);
        }

        /// <summary>お題を押した。</summary>
        public event Action ThemePressed;

        public event Action ShareRequested;

        /// <summary>確かめる画面で「戻す」を押した。</summary>
        public event Action ResetRequested;

        public event Action LicensesRequested;

        public void Show(Theme theme) => themeName.text = theme.Name;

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
            var actions = UiParts.Add(dialog, new VisualElement(), "decor-actions");
            UiParts.AddButton(actions, "やめる", () => ShowConfirmation(false));
            UiParts.AddButton(actions, "戻す", Confirm).AddToClassList("confirm-reset");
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
