using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>効果音・曲・振動を、それぞれ入れるか切るか。端末に残る。</summary>
    public sealed class FeelSettings
    {
        private readonly string prefix;

        // 曲のために毎フレーム確かめるので、そのたびに端末の設定を読まない
        private readonly Dictionary<Feel, bool> known = new Dictionary<Feel, bool>();

        /// <param name="prefix">設定の名前の頭。テストで、遊ぶときの設定と分ける。</param>
        public FeelSettings(string prefix = "feel") => this.prefix = prefix;

        public event Action Changed;

        public bool IsOn(Feel feel)
        {
            if (known.TryGetValue(feel, out var isOn)) return isOn;

            return known[feel] = PlayerPrefs.GetInt(KeyOf(feel), 1) != 0;
        }

        public void Set(Feel feel, bool isOn)
        {
            if (IsOn(feel) == isOn) return;

            known[feel] = isOn;
            PlayerPrefs.SetInt(KeyOf(feel), isOn ? 1 : 0);
            // 自動で書かれるのはアプリの終了時だけで、iOS ではその前に止められることがある
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>設定を消し、すべて入れた状態に戻す。</summary>
        internal void Forget()
        {
            foreach (var feel in Enum.GetValues(typeof(Feel)).Cast<Feel>()) PlayerPrefs.DeleteKey(KeyOf(feel));
            known.Clear();
        }

        private string KeyOf(Feel feel) => $"{prefix}.{feel}";
    }
}
