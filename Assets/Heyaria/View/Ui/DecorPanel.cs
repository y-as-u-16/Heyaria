using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Heyaria.View.UiParts;

namespace Heyaria.View
{
    /// <summary>画面の下（横向きでは右）のパネル。ふだんは足せる小物を並べ、家具を選ぶと色と操作に替わる。</summary>
    internal sealed class DecorPanel
    {
        /// <summary>横向きのときに、部屋を避ける幅。パネルの幅と余白の合計。</summary>
        public const float LandscapeWidth = 220f;

        // 横向きで、左の希望の一覧と右のパネルの間に、理由を収める余白
        private const float TroubleSideSpace = LandscapeWidth + 6f;

        // 横向きの 2 列で、どの機種でも収まるか、端が切れて続きがあると分かる数
        private const int MaxInTwoColumns = 6;

        private const long MinMessageMilliseconds = 2200;
        private const long MessageMillisecondsPerLetter = 110;

        private readonly VisualElement root;
        private readonly VisualElement panel;
        private readonly VisualElement foot;
        private readonly Label trouble;
        private readonly StepButtons steps;
        private readonly PageScroll tray;
        private readonly VisualElement row;
        private readonly VisualElement detail;
        private readonly Label title;
        private readonly VisualElement swatches;
        private readonly VisualElement putAway;
        private readonly Label message;
        private readonly List<AccessoryCard> cards;
        private readonly Func<Furniture, int> limitOf;
        private readonly Dictionary<string, VisualElement> swatchById = new Dictionary<string, VisualElement>();
        private IVisualElementScheduledItem hidingMessage;
        private Furniture shownFurniture;
        private RoomTrouble shownTrouble;

        /// <param name="parent">画面いっぱいの部品。</param>
        /// <param name="accessories">小物の一覧。</param>
        /// <param name="limitOf">今、部屋に置ける数。0 で、置いてもいなければ、一覧に出さない。</param>
        public DecorPanel(VisualElement parent, IEnumerable<Furniture> accessories, Func<Furniture, int> limitOf)
        {
            this.limitOf = limitOf;
            root = Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "decor");
            message = Add(root, new Label { pickingMode = PickingMode.Ignore }, "decor-message", HiddenClass);
            foot = Add(root, new VisualElement { pickingMode = PickingMode.Ignore }, "decor-foot");
            trouble = Add(foot, new Label(), "decor-trouble", HiddenClass);
            trouble.AddManipulator(new Clickable(() => TroublePressed?.Invoke()));
            steps = Add(foot, new StepButtons(), "decor-steps");
            steps.UndoRequested += () => UndoRequested?.Invoke();
            steps.RedoRequested += () => RedoRequested?.Invoke();
            panel = Add(root, new VisualElement(), "decor-panel");
            tray = Add(panel, new PageScroll(), "decor-tray");
            row = Add(tray, new VisualElement(), "decor-cards");
            cards = accessories.Select(accessory => new AccessoryCard(row, accessory, () => AddRequested?.Invoke(accessory))).ToList();

            detail = Add(panel, new VisualElement(), "decor-detail", HiddenClass);
            var header = Add(detail, new VisualElement(), "decor-header");
            title = Add(header, new Label(), "decor-title");
            AddButton(header, "×", () => CloseRequested?.Invoke()).AddToClassList("decor-close");
            swatches = Add(detail, new VisualElement(), "decor-swatches");
            var actions = Add(detail, new VisualElement(), "decor-actions");
            AddButton(actions, "回す", () => TurnRequested?.Invoke());
            putAway = AddButton(actions, "しまう", () => PutAwayRequested?.Invoke());
        }

        public event Action<Furniture> AddRequested;

        /// <summary>引数は色の ID。</summary>
        public event Action<string> PaintRequested;

        public event Action TurnRequested;

        public event Action PutAwayRequested;

        public event Action CloseRequested;

        public event Action UndoRequested;

        public event Action RedoRequested;

        /// <summary>引き渡せない理由を押した。</summary>
        public event Action TroublePressed;

        public void Show(RoomLayout layout, string selectedId)
        {
            foreach (var card in cards) card.Show(AccessoryRules.CountOf(layout, card.Accessory), limitOf(card.Accessory));
            row.EnableInClassList("many", cards.Count(card => card.IsShown) > MaxInTwoColumns);
            tray.EnableInClassList(HiddenClass, selectedId != null);
            detail.EnableInClassList(HiddenClass, selectedId == null);
            if (selectedId != null) ShowDetail(layout.Get(selectedId));
        }

        public void AllowSteps(bool canUndo, bool canRedo) => steps.Allow(canUndo, canRedo);

        /// <summary>赤くなっている理由を出したままにする。直ったら消す。</summary>
        /// <param name="current">先に直すとよい所。無ければ null。</param>
        public void ShowTrouble(RoomTrouble current)
        {
            if (shownTrouble == current) return;

            shownTrouble = current;
            trouble.EnableInClassList(HiddenClass, current == null);
            if (current != null) trouble.text = Prose(current.Text);
        }

        /// <summary>パネルとボタンを隠すか出す。知らせは、隠している間も出る。</summary>
        public void SetShown(bool isShown)
        {
            panel.EnableInClassList(HiddenClass, !isShown);
            foot.EnableInClassList(HiddenClass, !isShown);
            trouble.EnableInClassList("away", !isShown);
        }

        /// <summary>上にシートを重ねたか。横向きではシートの上からボタンがはみ出すので、重ねている間は見えなくする。</summary>
        // visible で見せると、住む人の場面で親が隠しても残ってしまう
        public void SetCovered(bool isCovered)
        {
            var visibility = isCovered ? Visibility.Hidden : new StyleEnum<Visibility>(StyleKeyword.Null);
            foot.style.visibility = visibility;
            trouble.style.visibility = visibility;
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            message.RemoveFromClassList(HiddenClass);
            hidingMessage?.Pause();
            hidingMessage = message.schedule.Execute(() => message.AddToClassList(HiddenClass))
                .StartingIn(Math.Max(MinMessageMilliseconds, text.Length * MessageMillisecondsPerLetter));
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape)
        {
            UiParts.Arrange(root, insets, isLandscape);
            // 横向きのボタンの横は部屋の真ん中に重なるので、部屋の下に出す。先頭に入れて、知らせを上に重ねる
            (isLandscape ? root : foot).Insert(0, trouble);
            trouble.style.left = isLandscape ? insets.x + TroubleSideSpace : new StyleLength(StyleKeyword.Null);
            trouble.style.right = isLandscape ? insets.z + TroubleSideSpace : new StyleLength(StyleKeyword.Null);
            tray.mode = isLandscape ? ScrollViewMode.Vertical : ScrollViewMode.Horizontal;
            tray.ToTop();
        }

        private void ShowDetail(PlacedFurniture item)
        {
            if (shownFurniture != item.Furniture) ShowFurniture(item.Furniture);
            title.text = item.Color == null ? item.Furniture.Name : $"{item.Furniture.Name}の色: <nobr>{item.Color.Name}</nobr>";
            foreach (var pair in swatchById) pair.Value.EnableInClassList("chosen", pair.Key == item.Color?.Id);
        }

        private void ShowFurniture(Furniture furniture)
        {
            shownFurniture = furniture;
            putAway.EnableInClassList(HiddenClass, !furniture.IsAccessory);
            swatches.EnableInClassList(HiddenClass, furniture.Colors.Count == 0);
            swatches.Clear();
            swatchById.Clear();
            foreach (var color in furniture.Colors) swatchById.Add(color.Id, AddSwatch(color));
        }

        private VisualElement AddSwatch(FurnitureColor color)
        {
            var swatch = Add(swatches, new VisualElement { name = color.Id }, "decor-swatch");
            swatch.AddManipulator(new Clickable(() => PaintRequested?.Invoke(color.Id)));
            Add(swatch, new VisualElement { pickingMode = PickingMode.Ignore }, "decor-swatch-color").style.backgroundColor = color.ToUnity();
            return swatch;
        }

        /// <summary>小物 1 種類。上限でも押せるようにして、足せない理由を知らせる。</summary>
        private sealed class AccessoryCard
        {
            private readonly VisualElement card;
            private readonly Label count;

            public AccessoryCard(VisualElement parent, Furniture accessory, Action onClick)
            {
                Accessory = accessory;
                card = Add(parent, new VisualElement { name = accessory.Id }, "decor-card");
                card.AddManipulator(new Clickable(onClick));
                Add(card, new AccessoryIcon(accessory.Id), "decor-icon");
                Add(card, new Label(accessory.Name) { pickingMode = PickingMode.Ignore }, "decor-card-name");
                count = Add(card, new Label { pickingMode = PickingMode.Ignore }, "decor-card-count");
            }

            public Furniture Accessory { get; }

            public bool IsShown { get; private set; }

            public void Show(int placed, int limit)
            {
                // 記録が壊れてお礼を失っても、部屋に置いてある分は残っている
                count.text = $"{placed} / {Math.Max(placed, limit)}";
                card.EnableInClassList("full", placed >= limit);
                IsShown = limit > 0 || placed > 0;
                card.EnableInClassList(HiddenClass, !IsShown);
            }
        }
    }
}
