using System;
using System.Collections.Generic;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// シーンに置いていない間取り 1 つ分の見た目。起動を遅くしないように、その間取りを使うときだけ読み込む。
    /// メニューの Heyaria > ほかの間取りの見た目を作り直す が作るので、手では直さない。
    /// </summary>
    public sealed class RoomStage : ScriptableObject
    {
        [SerializeField] private BakedRoom aboveRoom;
        [SerializeField] private BakedRoom eyeLevelRoom;
        [SerializeField] private RoomLook[] looks = Array.Empty<RoomLook>();

        /// <summary>上から見る部屋の元。</summary>
        public BakedRoom AboveRoom => aboveRoom;

        /// <summary>人の目線で見る部屋の元。</summary>
        public BakedRoom EyeLevelRoom => eyeLevelRoom;

        /// <summary>雰囲気ごとの見た目。</summary>
        public IReadOnlyList<RoomLook> Looks => looks;

        /// <summary>間取りの ID に合う見た目を読み込む。作っていなければ null。</summary>
        public static RoomStage Load(string roomId) => Resources.Load<RoomStage>(ResourceNameOf(roomId));

        /// <summary>Resources フォルダの中での名前。</summary>
        public static string ResourceNameOf(string roomId) => $"RoomStages/{roomId}";
    }
}
