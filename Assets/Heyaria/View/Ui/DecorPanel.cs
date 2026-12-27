using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>画面の下（横向きでは右）のパネル。ふだんは足せる小物を並べ、家具を選ぶと色と操作に替わる。</summary>
    internal sealed class DecorPanel
    {
        private const string HiddenClass = "hidden";
        private const string LandscapeClass = "landscape";
        private const long MessageMilliseconds = 2200;

        private readonly VisualElement root;
        private readonly VisualElement tray;
        private readonly VisualElement detail;
        private readonly Label title;
        private readonly VisualElement swatches;
        private readonly VisualElement putAway;
        private readonly Label message;
        private readonly List<AccessoryCard> cards;
        private readonly Dictionary<string, VisualElement> swatchById = new Dictionary<string, VisualElement>();
        private IVisualElementScheduledItem hidingMessage;
        private Furniture shownFurniture;

        public DecorPanel(VisualElement parent, IEnumerable<Furniture> accessories)
        {
            root = Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "decor");
            message = Add(root, new Label { pickingMode = PickingMode.Ignore }, "decor-message", HiddenClass);
            var panel = Add(root, new VisualElement(), "decor-panel");
            tray = Add(panel, new VisualElement(), "decor-tray");
            cards = accessories.Select(accessory => new AccessoryCard(tray, accessory, () => AddRequested?.Invoke(accessory))).ToList();

            detail = Add(panel, new VisualElement(), "decor-detail", HiddenClass);
            var header = Add(detail, new VisualElement(), "decor-header");
            title = Add(header, new Label(), "decor-title");
            AddButton(header, "閉じる", () => CloseRequested?.Invoke()).AddToClassList("decor-close");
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

        public void Show(RoomLayout layout, string selectedId)
        {
            foreach (var card in cards) card.Show(AccessoryRules.CountOf(layout, card.Accessory));
            tray.EnableInClassList(HiddenClass, selectedId != null);
            detail.EnableInClassList(HiddenClass, selectedId == null);
            if (selectedId != null) ShowDetail(layout.Get(selectedId));
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            message.RemoveFromClassList(HiddenClass);
            hidingMessage?.Pause();
            hidingMessage = message.schedule.Execute(() => message.AddToClassList(HiddenClass)).StartingIn(MessageMilliseconds);
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape)
        {
            root.style.paddingLeft = insets.x;
            root.style.paddingBottom = insets.y;
            root.style.paddingRight = insets.z;
            root.style.paddingTop = insets.w;
            root.EnableInClassList(LandscapeClass, isLandscape);
        }

        private void ShowDetail(PlacedFurniture item)
        {
            if (shownFurniture != item.Furniture) ShowFurniture(item.Furniture);
            foreach (var pair in swatchById) pair.Value.EnableInClassList("chosen", pair.Key == item.Color?.Id);
        }

        private void ShowFurniture(Furniture furniture)
        {
            shownFurniture = furniture;
            title.text = furniture.Colors.Count == 0 ? furniture.Name : $"{furniture.Name}の色";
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

        private static VisualElement AddButton(VisualElement parent, string text, Action onClick)
        {
            var button = Add(parent, new Label(text), "decor-button");
            button.AddManipulator(new Clickable(onClick));
            return button;
        }

        private static T Add<T>(VisualElement parent, T child, params string[] classes) where T : VisualElement
        {
            foreach (var name in classes) child.AddToClassList(name);
            parent.Add(child);
            return child;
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

            public void Show(int placed)
            {
                count.text = $"{placed} / {Accessory.Limit}";
                card.EnableInClassList("full", placed >= Accessory.Limit);
            }
        }
    }
}
