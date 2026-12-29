using System;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Heyaria.View
{
    /// <summary>書き出す画像 1 枚。部屋を写した絵に、お題や住む人とアプリの名前を重ねる。</summary>
    internal sealed class PhotoCard : IDisposable
    {
        public static readonly Vector2Int Size = new Vector2Int(1080, 1350);

        /// <summary>部屋を入れる場所。上の文と、右下のアプリの名前を避ける。左下が (0, 0)。</summary>
        public static readonly Rect RoomArea = new Rect(44f, 120f, 992f, 1010f);

        private const int DepthBits = 24;
        private const int Samples = 4;
        private const int JpgQuality = 88;

        private readonly RenderTexture picture;
        private readonly PanelSettings settings;
        private readonly GameObject panel;

        /// <param name="label">上に小さく入れる文。</param>
        /// <param name="title">上に大きく入れる文。</param>
        /// <param name="appName">右下に入れる名前。</param>
        /// <param name="screenSettings">画面のパネルの設定。文字の描き方をそろえるために写す。</param>
        /// <param name="drawRoom">渡した先に、部屋を画像いっぱいに写す。</param>
        public PhotoCard(string label, string title, string appName, PanelSettings screenSettings, Action<RenderTexture> drawRoom)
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
                AddTexts(panel.AddComponent<UIDocument>(), label, title, appName);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>文字が描かれたあと（作ってから 2 フレーム後）に呼ぶ。</summary>
        public byte[] ToPng() => Encode(pixels => pixels.EncodeToPNG());

        /// <summary>アルバムに残す、小さいファイル。<see cref="ToPng"/> と同じときに呼ぶ。</summary>
        public byte[] ToJpg() => Encode(pixels => pixels.EncodeToJPG(JpgQuality));

        private byte[] Encode(Func<Texture2D, byte[]> encode)
        {
            var active = RenderTexture.active;
            var pixels = new Texture2D(Size.x, Size.y, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = picture;
                pixels.ReadPixels(new Rect(Vector2.zero, Size), 0, 0);
                return encode(pixels);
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

        private void AddTexts(UIDocument document, string label, string title, string appName)
        {
            document.panelSettings = settings;
            var root = UiParts.Add(document.rootVisualElement, new VisualElement(), "photo");
            UiParts.Add(root, new Label(label), "photo-label");
            UiParts.Add(root, new Label(title), "photo-theme");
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
