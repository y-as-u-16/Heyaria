using UnityEngine;

namespace Heyaria.View
{
    /// <summary>部屋を読み込めなかったことを画面に出す。</summary>
    internal sealed class LoadErrorMessage : MonoBehaviour
    {
        private const int CharactersPerShortSide = 22;

        private string detail = "";

        public static void Show(string detail)
        {
            new GameObject(nameof(LoadErrorMessage)).AddComponent<LoadErrorMessage>().detail = detail;
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Min(Screen.width, Screen.height) / CharactersPerShortSide,
                wordWrap = true,
            };
            // 既定の白い文字は、明るい背景では読めない
            style.normal.textColor = Color.black;
            GUI.Label(Screen.safeArea, $"部屋を読み込めませんでした\n\n{detail}", style);
        }
    }
}
