using System;
using System.Collections.Generic;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 間取りごとの見た目の入れ替え。最初の間取りはシーンに置いてあるものを使い、ほかの間取りは使う間だけ読み込む。
    /// </summary>
    internal sealed class RoomScenery : IDisposable
    {
        private readonly BakedRoom sceneAbove;
        private readonly BakedRoom sceneEyeLevel;
        private readonly IReadOnlyCollection<RoomLook> sceneLooks;
        private readonly Transform parent;
        private RoomStage stage;

        /// <param name="sceneAbove">シーンに置いた、上から見る部屋。無ければ null。</param>
        /// <param name="sceneEyeLevel">シーンに置いた、人の目線で見る部屋。無ければ null。</param>
        /// <param name="sceneLooks">シーンに置いた部屋の、雰囲気ごとの見た目。</param>
        /// <param name="parent">読み込んだ部屋を置く所。</param>
        public RoomScenery(BakedRoom sceneAbove, BakedRoom sceneEyeLevel, IReadOnlyCollection<RoomLook> sceneLooks, Transform parent)
        {
            this.sceneAbove = sceneAbove;
            this.sceneEyeLevel = sceneEyeLevel;
            this.sceneLooks = sceneLooks;
            this.parent = parent;
            Above = sceneAbove;
            EyeLevel = sceneEyeLevel;
        }

        /// <summary>今の間取りの、上から見る部屋。無ければ null。</summary>
        public BakedRoom Above { get; private set; }

        /// <summary>今の間取りの、人の目線で見る部屋。無ければ null。</summary>
        public BakedRoom EyeLevel { get; private set; }

        /// <summary>今の間取りと雰囲気に合う見た目。</summary>
        public RoomLook LookOf(RoomStyle style) => (stage == null ? null : RoomLook.Find(stage.Looks, style)) ?? RoomLook.Find(sceneLooks, style);

        /// <summary>この間取りの見た目に入れ替え、上から見る部屋だけを出す。</summary>
        /// <returns>焼き込んだ部屋があるか。間取りを直したあとに作り直していなければ false。</returns>
        public bool TryUse(Room room)
        {
            Unload();
            if (sceneAbove != null && sceneAbove.TryUse(room)) return true;

            stage = RoomStage.Load(room.Id);
            if (stage == null || !stage.AboveRoom.IsMadeFrom(room))
            {
                stage = null;
                return false;
            }

            Above = UnityEngine.Object.Instantiate(stage.AboveRoom, parent);
            EyeLevel = UnityEngine.Object.Instantiate(stage.EyeLevelRoom, parent);
            EyeLevel.gameObject.SetActive(false);
            return true;
        }

        public void Dispose() => Unload();

        private void Unload()
        {
            if (stage == null) return;

            SceneObjects.Destroy(Above.gameObject);
            SceneObjects.Destroy(EyeLevel.gameObject);
            stage = null;
            Above = sceneAbove;
            EyeLevel = sceneEyeLevel;
            // 焼き込んだ光の画像は大きいので、使わない間取りの分を残さない
            if (Application.isPlaying) Resources.UnloadUnusedAssets();
        }
    }
}
