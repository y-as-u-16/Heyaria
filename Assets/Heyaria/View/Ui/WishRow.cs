using System;
using Heyaria.Rules;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>希望 1 つの行。印と文と、必ずかなえるものなら札を並べる。</summary>
    internal sealed class WishRow : VisualElement
    {
        private readonly WishTick tick;

        /// <param name="wish">希望。</param>
        /// <param name="onClick">押したとき。押せない行にするなら null。</param>
        public WishRow(Wish wish, Action onClick = null)
        {
            Wish = wish;
            name = wish.Id;
            AddToClassList("wish");
            tick = UiParts.Add(this, new WishTick());
            UiParts.Add(this, new Label(wish.Text) { pickingMode = PickingMode.Ignore }, "wish-text");
            if (wish.IsRequired) UiParts.Add(this, new Label("必ず") { pickingMode = PickingMode.Ignore }, "wish-required");
            if (onClick != null) this.AddManipulator(new Clickable(onClick));
        }

        public Wish Wish { get; }

        public bool IsGranted
        {
            get => tick.IsGranted;
            set => tick.IsGranted = value;
        }
    }
}
