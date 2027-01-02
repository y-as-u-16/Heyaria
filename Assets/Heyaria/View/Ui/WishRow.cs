using System;
using Heyaria.Rules;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>希望 1 つの行。印と文と、必ずかなえるものと「おまかせ」なら札を並べる。2 人の依頼では、文を広く使えるように、札を名前の下に重ねる。</summary>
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
            var owned = owner == null ? null : UiParts.Add(this, new VisualElement { pickingMode = PickingMode.Ignore }, "wish-owned");
            if (owned != null) UiParts.Add(owned, new Label(owner) { pickingMode = PickingMode.Ignore }, "wish-from");
            UiParts.Add(this, new Label(wish.Text) { pickingMode = PickingMode.Ignore }, "wish-text");
            if (wish.IsRequired) UiParts.Add(owned ?? this, new Label("必ず") { pickingMode = PickingMode.Ignore }, "wish-required");
            if (wish.Mood != null) UiParts.Add(owned ?? this, new Label("おまかせ") { pickingMode = PickingMode.Ignore }, "wish-required", "wish-mood");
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
