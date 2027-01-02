using Heyaria.Rules;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>ひと言の部品。2 人で暮らすなら、話す人の名前を上に付ける。</summary>
    internal static class SpeechBubble
    {
        public static void AddTo(VisualElement parent, SpokenLine line)
        {
            var bubble = UiParts.Add(parent, new VisualElement { pickingMode = PickingMode.Ignore }, "speech-bubble");
            if (line.Who != null) UiParts.Add(bubble, new Label(line.Who) { enableRichText = false, pickingMode = PickingMode.Ignore }, "speech-who");
            UiParts.AddProse(bubble, line.Words, "speech-line").pickingMode = PickingMode.Ignore;
        }
    }
}
