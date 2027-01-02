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
        /// <param name="owner">だれの希望か。1 人で暮らすなら null。</param>
        /// <param name="onClick">押したとき。押せない行にするなら null。</param>
        public WishRow(Wish wish, string owner, Action onClick = null)
        {
            Wish = wish;
            name = wish.Id;
            AddToClassList("wish");
            tick = UiParts.Add(this, new WishTick());
            if (owner != null) UiParts.Add(this, new Label(owner) { pickingMode = PickingMode.Ignore }, "wish-from");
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
