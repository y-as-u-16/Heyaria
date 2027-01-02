using System;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>「はい」か「いいえ」を答えてもらう小さな画面。全体を覆い、答えるまでほかの操作をさせない。</summary>
    internal sealed class ConfirmDialog
    {
        private readonly VisualElement cover;
        private readonly Label title;
        private readonly Label text;

        /// <param name="parent">画面いっぱいの部品。覆うものより、あとに作る。</param>
        /// <param name="no">やめるボタンの名前。</param>
        /// <param name="yes">進むボタンの名前。</param>
        /// <param name="yesClass">進むボタンの見た目。</param>
        public ConfirmDialog(VisualElement parent, string no, string yes, string yesClass)
        {
            cover = UiParts.Add(parent, new VisualElement(), "confirm", UiParts.HiddenClass);
            var dialog = UiParts.Add(cover, new VisualElement(), "confirm-dialog");
            title = UiParts.Add(dialog, new Label(), "confirm-title");
            text = UiParts.Add(dialog, new Label(), "confirm-text");
            var answers = UiParts.Add(dialog, new VisualElement(), "decor-actions");
            UiParts.AddButton(answers, no, Hide);
            UiParts.AddButton(answers, yes, Accept).AddToClassList(yesClass);
        }

        /// <summary>進むボタンを押した。</summary>
        public event Action Accepted;

        public void Show(string newTitle, string newText)
        {
            title.text = newTitle;
            text.text = newText;
            cover.RemoveFromClassList(UiParts.HiddenClass);
        }

        private void Hide() => cover.AddToClassList(UiParts.HiddenClass);

        private void Accept()
        {
            Hide();
            Accepted?.Invoke();
        }
    }
}
