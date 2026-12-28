using System.Collections.Generic;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 上からの視点と人の目線の切り替え。天井と高い壁のある専用の部屋と光に入れ替えるので、上から見る部屋には手を加えない。
    /// </summary>
    internal sealed class EyeLevelMode
    {
        private readonly Camera camera;
        private readonly Light furnitureLight;
        private readonly BakedRoom aboveRoom;
        private readonly BakedRoom eyeLevelRoom;
        private readonly float tapSlop;
        private GestureReader gestures;
        private EyeCamera lastView;
        private float aboveNearClip;

        /// <param name="camera">部屋を写すカメラ。</param>
        /// <param name="furnitureLight">家具を照らす光。</param>
        /// <param name="aboveRoom">上から見る部屋。無ければ null。</param>
        /// <param name="eyeLevelRoom">人の目線で見る部屋。無ければ null。</param>
        /// <param name="tapSlop">タップとみなす、指のずれの上限（ピクセル）。</param>
        public EyeLevelMode(Camera camera, Light furnitureLight, BakedRoom aboveRoom, BakedRoom eyeLevelRoom, float tapSlop)
        {
            this.camera = camera;
            this.furnitureLight = furnitureLight;
            this.aboveRoom = aboveRoom;
            this.eyeLevelRoom = eyeLevelRoom;
            this.tapSlop = tapSlop;
        }

        /// <summary>人の目線で見ている間の、見回しと歩き。上から見ていれば null。</summary>
        public EyeWalk Walk { get; private set; }

        public bool IsOn => Walk != null;

        /// <summary>この部屋と雰囲気を、人の目線で見られるように作ってあるか。</summary>
        public bool IsReadyFor(Room room, RoomLook look)
        {
            return look.EyeLevel != null && aboveRoom != null && aboveRoom.IsMadeFrom(room) && eyeLevelRoom != null && eyeLevelRoom.IsMadeFrom(room);
        }

        /// <summary>部屋の中に入る。立てる場所が無ければ、何も変えずに false を返す。</summary>
        public bool TryEnter(RoomLayout layout, RoomLook look, Vector2 screen)
        {
            if (!EyeWalk.TryEnter(layout, screen, lastView, out var walk)) return false;

            Walk = walk;
            gestures = new GestureReader(walk, tapSlop);
            // 切り替える前から触れている指で、歩き出さないようにする
            gestures.WaitForRelease();
            aboveNearClip = camera.nearClipPlane;
            camera.nearClipPlane = EyeCamera.NearClip;
            Swap(look.EyeLevel, aboveRoom, eyeLevelRoom);
            Follow(0f);
            return true;
        }

        /// <param name="look">今の雰囲気の、上から見るときの見た目。</param>
        public void Leave(RoomLook look)
        {
            lastView = Walk.Camera;
            Walk = null;
            camera.nearClipPlane = aboveNearClip;
            camera.fieldOfView = OrbitCamera.FieldOfView;
            Swap(look, eyeLevelRoom, aboveRoom);
        }

        public void Read(IReadOnlyList<Finger> fingers) => gestures.Read(fingers);

        public void Follow(float deltaTime)
        {
            Walk.Advance(deltaTime);
            camera.fieldOfView = Walk.Camera.FieldOfView;
            camera.transform.SetPositionAndRotation(Walk.Camera.Position, Walk.Camera.Rotation);
        }

        private void Swap(RoomLook look, BakedRoom hidden, BakedRoom shown)
        {
            hidden.gameObject.SetActive(false);
            shown.gameObject.SetActive(true);
            shown.Wear(look);
            look.LightUp(furnitureLight, camera);
        }
    }
}
