using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>飾っている間の、希望の一覧。希望を押すと、同じ枠の中でヒントに替わる。</summary>
    internal sealed class WishCard
    {
        private const string JustGrantedClass = "just-granted";
        private const long CelebrationMilliseconds = 450;

        private readonly VisualElement root;
        private readonly VisualElement list;
        private readonly Label title;
        private readonly PageScroll rowArea;
        private readonly VisualElement hint;
        private readonly VisualElement hintHeader;
        private readonly Label hintTitle;
        private readonly Label hintText;
        private readonly WishTick hintTick;
        private IReadOnlyList<WishRow> rows = Array.Empty<WishRow>();
        private ResidentRequest request;

        public WishCard(VisualElement parent)
        {
            root = UiParts.Add(parent, new VisualElement(), "wishes", UiParts.HiddenClass);
            list = UiParts.Add(root, new VisualElement(), "wishes-list");
            title = UiParts.Add(list, new Label(), "wishes-title");
            rowArea = UiParts.Add(list, new PageScroll(), "wishes-rows");
            hint = UiParts.Add(root, new VisualElement(), UiParts.HiddenClass);
            hintHeader = UiParts.Add(hint, new VisualElement(), "wish");
            hintTick = UiParts.Add(hintHeader, new WishTick());
            hintTitle = UiParts.Add(hintHeader, new Label(), "wish-text", "hint-title");
            hintText = UiParts.Add(hint, new Label(), "hint-text");
            UiParts.AddButton(hint, "希望の一覧にもどる", CloseHint).AddToClassList("hint-back");
        }

        /// <summary>ヒントを見ている希望。見ていなければ null。</summary>
        public Wish OpenWish { get; private set; }

        /// <param name="newRequest">依頼。自由に飾るなら null で、枠ごと隠す。</param>
        public void Show(ResidentRequest newRequest)
        {
            request = newRequest;
            CloseHint();
            root.EnableInClassList(UiParts.HiddenClass, request == null);
            title.EnableInClassList("shared", request != null && request.Residents.Count > 0);
            rowArea.ToTop();
            rowArea.Clear();
            rows = request == null
                ? Array.Empty<WishRow>()
                : (IReadOnlyList<WishRow>)request.Wishes.Select(wish => UiParts.Add(rowArea, new WishRow(wish, request.OwnerOf(wish), () => OpenHint(wish)))).ToList();
        }

        /// <summary>かなった印を付けたり外したりする。</summary>
        public void Follow(IReadOnlyList<Wish> granted)
        {
            if (request == null) return;

            title.text = $"{(request.Residents.Count == 0 ? $"{request.Name}の希望" : MoodsOf(granted))}　<nobr>{granted.Count} / {rows.Count}</nobr>";
            foreach (var row in rows) row.IsGranted = granted.Contains(row.Wish);
            ShowHintTick();
        }

        /// <summary>新しくかなった希望の行を、短く光らせる。</summary>
        public void Celebrate(IReadOnlyList<Wish> fresh)
        {
            foreach (var row in rows.Where(row => fresh.Contains(row.Wish))) Flash(row);
            if (OpenWish != null && fresh.Contains(OpenWish)) Flash(hintHeader);
        }

        public void CloseHint() => OpenHint(null);

        private string MoodsOf(IReadOnlyList<Wish> granted)
        {
            return string.Join("・", request.Residents.Select(resident => $"{resident.Name} {(request.IsHappy(resident, granted) ? "うれしい" : "もう少し")}"));
        }

        private static void Flash(VisualElement row)
        {
            row.AddToClassList(JustGrantedClass);
            row.schedule.Execute(() => row.RemoveFromClassList(JustGrantedClass)).StartingIn(CelebrationMilliseconds);
        }

        private void OpenHint(Wish wish)
        {
            OpenWish = wish;
            list.EnableInClassList(UiParts.HiddenClass, wish != null);
            hint.EnableInClassList(UiParts.HiddenClass, wish == null);
            if (wish == null) return;

            hintTitle.text = request.TextOf(wish);
            hintText.text = UiParts.Prose(wish.Hint);
            ShowHintTick();
        }

        private void ShowHintTick()
        {
            if (OpenWish != null) hintTick.IsGranted = rows.First(row => row.Wish == OpenWish).IsGranted;
        }
    }
}
