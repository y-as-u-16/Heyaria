using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Heyaria.View.Tests
{
    /// <summary>部品を、端末と同じ広さの画面に並べて押してみる場所。</summary>
    internal sealed class UiStage : IDisposable
    {
        /// <summary>横向きの iPhone SE・13 mini・17 Pro と、縦向きの SE・13 mini・17 Pro。余白は切り欠きとホームバー。大きさは pt でなく、PanelSettings と同じ 1/163 インチ。</summary>
        public static readonly (Vector2Int Size, Vector4 Insets)[] Phones =
        {
            (new Vector2Int(667, 375), Vector4.zero),
            (new Vector2Int(801, 370), new Vector4(49f, 21f, 49f, 0f)),
            (new Vector2Int(929, 427), new Vector4(66f, 22f, 66f, 0f)),
            (new Vector2Int(375, 667), new Vector4(0f, 0f, 0f, 20f)),
            (new Vector2Int(370, 801), new Vector4(0f, 34f, 0f, 49f)),
            (new Vector2Int(427, 929), new Vector4(0f, 36f, 0f, 66f)),
        };

        private readonly PanelSettings settings;
        private readonly GameObject gameObject;
        private RenderTexture screen;

        public UiStage()
        {
            var source = AssetDatabase.FindAssets("t:PanelSettings", new[] { "Assets/Heyaria" }).Select(AssetDatabase.GUIDToAssetPath).Single();
            settings = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>(source));
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            Resize(Phones.Last().Size);
            gameObject = new GameObject("UiStage");
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = settings;
            Root = document.rootVisualElement;
        }

        public VisualElement Root { get; }

        public void Resize(Vector2Int size)
        {
            var old = screen;
            screen = new RenderTexture(size.x, size.y, 24);
            settings.targetTexture = screen;
            if (old != null) Object.DestroyImmediate(old);
        }

        public static IEnumerator WaitForLayout()
        {
            for (var i = 0; i < 3; i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            }
        }

        /// <summary>画面に出ている文。改行を調整する印は除く。</summary>
        public IReadOnlyList<string> ShownTexts() => Root.Query<Label>().ToList().Where(IsShown).Select(label => label.text.Replace("<nobr>", "").Replace("</nobr>", "")).ToList();

        public static bool IsShown(VisualElement element)
        {
            for (var each = element; each != null; each = each.parent)
            {
                if (each.ClassListContains("hidden")) return false;
            }

            return true;
        }

        public void Click(string text) => Click(Root.Query<Label>(className: "decor-button").ToList().First(label => label.text == text && IsShown(label)));

        public static void Click(VisualElement target)
        {
            var press = new Event { type = EventType.MouseDown, mousePosition = target.worldBound.center, clickCount = 1 };
            using (var down = PointerDownEvent.GetPooled(press)) Send(down, target);
            press.type = EventType.MouseUp;
            using (var up = PointerUpEvent.GetPooled(press)) Send(up, target);
        }

        public void Dispose()
        {
            Object.DestroyImmediate(gameObject);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(screen);
        }

        private static void Send(EventBase message, VisualElement target)
        {
            message.target = target;
            target.SendEvent(message);
        }
    }
}
