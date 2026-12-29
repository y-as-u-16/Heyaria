using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using System.Text;
#endif

namespace Heyaria.View
{
    /// <summary>
    /// 画面の文字に使う、iPhone に入っているフォント。
    /// 起動のたびに iPhone の全フォントを探す Unity の動きも止める。止めないと、最初の画面が数秒遅れる。
    /// </summary>
    internal static class SystemFont
    {
        /// <summary>前から順に、文字を持っているものを使う。指定しないときに Unity が選ぶ組と同じ。</summary>
        public static readonly IReadOnlyList<string> Names = new[] { "ArialMT", "HiraKakuProN-W3" };

        private const int PointSize = 90;
        private const int Padding = 9;
        private const int AtlasSize = 1024;

        /// <summary>フォントが 1 つでも見つからなければ何もしない。遅くはなるが、文字は出る。</summary>
        public static void Apply(PanelSettings settings) => Apply(settings, Load);

        /// <param name="settings">文字の設定を入れるパネル。</param>
        /// <param name="load">名前からフォントを読む。見つからなければ null を返す。</param>
        internal static void Apply(PanelSettings settings, Func<string, FontAsset> load)
        {
            var fonts = Names.Select(load).ToList();
            if (fonts.All(font => font != null)) settings.textSettings = TextSettingsOf(fonts);
            else if (!Application.isEditor) Debug.LogWarning($"フォントが見つからないため、Unity に探させます: {string.Join(", ", Names)}");
        }

        private static PanelTextSettings TextSettingsOf(IReadOnlyList<FontAsset> fonts)
        {
            fonts[0].fallbackFontAssetTable = fonts.Skip(1).ToList();
            var settings = ScriptableObject.CreateInstance<PanelTextSettings>();
            settings.defaultFontAsset = fonts[0];
            SkipSearchingAllFonts(settings);
            return settings;
        }

        // フォントを指定しても、UITKTextJobSystem が必ず全フォントを探す（6000.7.1f1）。止める設定が無いので、探し終えたことにする
        private static void SkipSearchingAllFonts(TextSettings settings)
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var found = typeof(TextSettings).GetField("m_FallbackOSFontAssets", hidden);
            var isSearched = typeof(TextSettings).GetField("m_FallbackOSFontAssetsInitialized", hidden);
            if (found == null || isSearched == null)
            {
                Debug.LogWarning("Unity の中の作りが変わり、全フォントを探すのを止められませんでした。起動が遅くなります");
                return;
            }

            found.SetValue(settings, new List<FontAsset>());
            isSearched.SetValue(settings, true);
        }

#if UNITY_IOS && !UNITY_EDITOR
        private const int MaxPathBytes = 1024;

        private static FontAsset Load(string name)
        {
            var path = new StringBuilder(MaxPathBytes);
            var face = HeyariaFindSystemFont(name, path, path.Capacity);
            return face < 0 ? null : FontAsset.CreateFontAsset(path.ToString(), face, PointSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize);
        }

        [DllImport("__Internal")]
        private static extern int HeyariaFindSystemFont(string postScriptName, StringBuilder path, int capacity);
#else
        private static FontAsset Load(string name) => null;
#endif
    }
}
