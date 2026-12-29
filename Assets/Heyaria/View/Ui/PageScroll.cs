using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>指で送れる中身。棒は出さない。</summary>
    internal sealed class PageScroll : ScrollView
    {
        private readonly float decelerationRate;

        public PageScroll() : base(ScrollViewMode.Vertical)
        {
            verticalScrollerVisibility = ScrollerVisibility.Hidden;
            horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            decelerationRate = scrollDecelerationRate;
            RegisterCallback<PointerDownEvent>(_ => scrollDecelerationRate = decelerationRate, TrickleDown.TrickleDown);
        }

        public void ToTop() => scrollOffset = Vector2.zero;

        /// <summary>ページを隠すときに呼ぶ。はじいた勢いは隠しても残り、次に開くと文が流れるので、次に触れるまで止める。</summary>
        public void Stop() => scrollDecelerationRate = 0f;
    }
}
