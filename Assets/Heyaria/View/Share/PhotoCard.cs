using System;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Heyaria.View
{
    /// <summary>書き出す画像 1 枚。部屋を写した絵に、お題とアプリの名前を重ねる。</summary>
    internal sealed class PhotoCard : IDisposable
    {
        public static readonly Vector2Int Size = new Vector2Int(1080, 1350);

        /// <summary>部屋を入れる場所。上のお題と、右下のアプリの名前を避ける。左下が (0, 0)。</summary>
        public static readonly Rect RoomArea = new Rect(44f, 120f, 992f, 1010f);

        private const int DepthBits = 24;
        private const int Samples = 4;

        private readonly RenderTexture picture;
        private readonly PanelSettings settings;
        private readonly GameObject panel;

        /// <param name="theme">お題。</param>
        /// <param name="appName">右下に入れる名前。</param>
        /// <param name="screenSettings">画面のパネルの設定。文字の描き方をそろえるために写す。</param>
        /// <param name="drawRoom">渡した先に、部屋を画像いっぱいに写す。</param>
        public PhotoCard(Theme theme, string appName, PanelSettings screenSettings, Action<RenderTexture> drawRoom)
        {
            picture = new RenderTexture(Size.x, Size.y, DepthBits) { name = "Photo" };
            try
            {
                DrawRoom(drawRoom);

                // 部屋の絵を部品として重ねると、影の半透明が残って白くにじむ。絵の上に文字だけを描く
                settings = Object.Instantiate(screenSettings);
                settings.targetTexture = picture;
                settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                settings.scale = 1f;
                settings.clearColor = false;

                panel = new GameObject("Photo");
                AddTexts(panel.AddComponent<UIDocument>(), theme, appName);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>文字が描かれたあと（作ってから 2 フレーム後）に呼ぶ。</summary>
        public byte[] ToPng()
        {
            var active = RenderTexture.active;
            var pixels = new Texture2D(Size.x, Size.y, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = picture;
                pixels.ReadPixels(new Rect(Vector2.zero, Size), 0, 0);
                return pixels.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = active;
                SceneObjects.Destroy(pixels);
            }
        }

        public void Dispose()
        {
            SceneObjects.Destroy(panel);
            SceneObjects.Destroy(settings);
            picture.Release();
            SceneObjects.Destroy(picture);
        }

        private void AddTexts(UIDocument document, Theme theme, string appName)
        {
            document.panelSettings = settings;
            var root = UiParts.Add(document.rootVisualElement, new VisualElement(), "photo");
            UiParts.Add(root, new Label("お題"), "photo-label");
            UiParts.Add(root, new Label(theme.Name), "photo-theme");
            UiParts.Add(root, new Label(appName), "photo-app");
        }

        private void DrawRoom(Action<RenderTexture> drawRoom)
        {
            var smooth = RenderTexture.GetTemporary(Size.x, Size.y, DepthBits, RenderTextureFormat.Default, RenderTextureReadWrite.Default, Samples);
            try
            {
                drawRoom(smooth);
                Graphics.Blit(smooth, picture);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(smooth);
            }
        }
    }
}
