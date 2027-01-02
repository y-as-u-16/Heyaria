using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>始める前に読む、住む人の手紙と希望。</summary>
    internal sealed class LetterPage
    {
        private readonly CoverPage page;

        public LetterPage(VisualElement parent) => page = new CoverPage(parent, "letter", Hide);

        /// <summary>この依頼の部屋を飾り始める。</summary>
        public event Action<ResidentRequest> Started;

        /// <param name="request">依頼。</param>
        /// <param name="previous">つづきの依頼なら、前の依頼。最初の配置から始まるなら null。</param>
        /// <param name="isStarted">途中まで飾ってあるか。</param>
        /// <param name="startStyle">始まりの雰囲気。</param>
        public void Show(ResidentRequest request, ResidentRequest previous, bool isStarted, RoomStyle startStyle)
        {
            page.Body.Clear();
            UiParts.Add(page.Body, new Label(request.Title), "page-lead");
            UiParts.AddProse(page.Body, request.Letter, "page-speech");
            if (previous == null) AddWishes(request, request.Wishes);
            else AddWishesSince(previous, request);
            UiParts.AddProse(page.Body, "「必ず」の希望がかなうと、引き渡せます。迷ったら、飾っている間に希望をタップすると、ヒントが見られます。", "page-text");
            if (request.Mood != null) UiParts.AddProse(page.Body, "「おまかせ」は、決まった答えがありません。好きなように飾ってください。", "page-text");
            if (!isStarted && startStyle != null) UiParts.AddProse(page.Body, $"部屋は「{startStyle.Name}」で始まります。飾っている間に「雰囲気」を押すと、いつでも変えられます。", "page-text");
            var start = UiParts.AddButton(page.Body, isStarted ? "つづきから飾る" : "この部屋を飾る", () => Started?.Invoke(request));
            start.AddToClassList("page-button");
            start.AddToClassList("page-main");
            page.Show($"{request.Name}の依頼");
        }

        public void Hide() => page.Hide();

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => page.Arrange(insets, isLandscape);

        private void AddWishesSince(ResidentRequest previous, ResidentRequest request)
        {
            UiParts.AddProse(page.Body, "前に引き渡した部屋から始まります。前の部屋も写真も、そのまま残ります。", "page-text");
            var known = request.Wishes.Where(wish => previous.Wishes.Any(old => old.Id == wish.Id)).ToList();
            UiParts.Add(page.Body, new Label("新しい希望"), "page-lead");
            AddWishes(request, request.Wishes.Except(known));
            UiParts.Add(page.Body, new Label("前からの希望"), "page-lead");
            AddWishes(request, known);
        }

        private void AddWishes(ResidentRequest request, IEnumerable<Wish> wishes)
        {
            foreach (var wish in wishes) UiParts.Add(page.Body, new WishRow(wish, request.OwnerOf(wish)));
        }
    }
}
