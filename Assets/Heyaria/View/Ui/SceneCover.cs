using System;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>住む人の場面を見ている間の画面。ほかの部品を隠し、どこをタップしてもとばせる。</summary>
    internal sealed class SceneCover
    {
        private const string WatchingClass = "watching";
        private readonly VisualElement screen;
        private readonly VisualElement root;
        private readonly VisualElement words;
        private SpokenLine shown;

        public SceneCover(VisualElement screen)
        {
            this.screen = screen;
            root = UiParts.Add(screen, new VisualElement(), "scene-cover", UiParts.HiddenClass);
            root.AddManipulator(new Clickable(() => Skipped?.Invoke()));
            words = UiParts.Add(root, new VisualElement { pickingMode = PickingMode.Ignore }, "scene-words");
            UiParts.Add(root, new Label("タップでとばす") { pickingMode = PickingMode.Ignore }, "scene-skip");
        }

        public event Action Skipped;

        public void SetShown(bool isShown)
        {
            screen.EnableInClassList(WatchingClass, isShown);
            root.EnableInClassList(UiParts.HiddenClass, !isShown);
            if (isShown) root.BringToFront();
        }

        /// <param name="line">住む人がいま話している言葉。だれも話していなければ null。</param>
        public void Say(SpokenLine line)
        {
            if (line == shown) return;

            shown = line;
            words.Clear();
            if (line != null) SpeechBubble.AddTo(words, line);
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape) => UiParts.Arrange(root, insets, isLandscape);
    }
}
