using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>ときどき使う操作をまとめたシート。下のパネル（横向きでは右のパネル）の上に重ねる。「最初に戻す」は、戻す前に必ず確かめる。</summary>
    internal sealed class RoomMenu
    {
        private readonly VisualElement root;
        private readonly VisualElement confirmation;
        private readonly FeelSettings settings;

        /// <param name="parent">画面いっぱいの部品。下のパネルを覆うため、そのあとに作る。</param>
        /// <param name="settings">音と振動の設定。押すとその場で変える。</param>
        public RoomMenu(VisualElement parent, FeelSettings settings)
        {
            this.settings = settings;
            root = UiParts.Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "decor", UiParts.HiddenClass);
            var sheet = UiParts.Add(root, new VisualElement(), "decor-panel", "menu");
            var header = UiParts.Add(sheet, new VisualElement(), "decor-header");
            UiParts.Add(header, new Label("メニュー"), "decor-title");
            UiParts.AddButton(header, "×", Hide).AddToClassList("decor-close");
            var items = UiParts.Add(sheet, new VisualElement(), "menu-items");
            AddItem(items, "依頼をえらぶ", () => RequestsRequested?.Invoke());
            AddItem(items, "アルバム", () => AlbumRequested?.Invoke());
            AddItem(items, "お題と雰囲気", () => StylesRequested?.Invoke());
            AddItem(items, "画像を共有", () => ShareRequested?.Invoke());
            AddItem(items, "最初に戻す", () => ShowConfirmation(true));
            AddItem(items, "ライセンス", () => LicensesRequested?.Invoke());
            var switches = UiParts.Add(sheet, new VisualElement(), "menu-switches");
            AddSwitch(switches, "効果音", Feel.Sound);
            AddSwitch(switches, "曲", Feel.Music);
            AddSwitch(switches, "振動", Feel.Haptics);
            confirmation = CreateConfirmation(parent);
        }

        public event Action RequestsRequested;

        public event Action AlbumRequested;

        public event Action StylesRequested;

        public event Action ShareRequested;

        /// <summary>確かめる画面で「戻す」を押した。</summary>
        public event Action ResetRequested;

        public event Action LicensesRequested;

        /// <summary>音か振動を、入れるか切るかした。</summary>
        public event Action<Feel> FeelSwitched;

        public bool IsShown => !root.ClassListContains(UiParts.HiddenClass);

        public void Show() => root.RemoveFromClassList(UiParts.HiddenClass);

        public void Hide() => root.AddToClassList(UiParts.HiddenClass);

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => UiParts.Arrange(root, insets, isLandscape);

        private void AddItem(VisualElement parent, string text, Action onClick)
        {
            UiParts.AddButton(parent, text, () =>
            {
                Hide();
                onClick();
            }).AddToClassList("menu-item");
        }

        private void AddSwitch(VisualElement parent, string text, Feel feel)
        {
            var button = UiParts.Add(parent, new VisualElement(), "decor-button", "menu-switch");
            UiParts.Add(button, new Label(text) { pickingMode = PickingMode.Ignore }, "switch-name");
            var state = UiParts.Add(button, new Label { pickingMode = PickingMode.Ignore }, "switch-state");
            ShowState();
            button.AddManipulator(new Clickable(() =>
            {
                settings.Set(feel, !settings.IsOn(feel));
                ShowState();
                FeelSwitched?.Invoke(feel);
            }));

            void ShowState()
            {
                var isOn = settings.IsOn(feel);
                state.text = isOn ? "オン" : "オフ";
                button.EnableInClassList("off", !isOn);
            }
        }

        /// <summary>画面全体を覆い、答えるまでほかの操作をさせない。</summary>
        private VisualElement CreateConfirmation(VisualElement parent)
        {
            var cover = UiParts.Add(parent, new VisualElement(), "confirm", UiParts.HiddenClass);
            var dialog = UiParts.Add(cover, new VisualElement(), "confirm-dialog");
            UiParts.Add(dialog, new Label("この部屋を最初に戻しますか？"), "confirm-title");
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
