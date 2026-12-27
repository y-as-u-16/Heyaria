using UnityEngine;

namespace Heyaria.View
{
    /// <summary>家具を除いた、部屋そのものの見た目。</summary>
    internal interface IRoomShell
    {
        /// <summary>歩いて行けない窓やベランダを赤くする。</summary>
        void Show(RoomProblems problems);

        void Follow(Quaternion cameraRotation, float deltaTime);
    }
}
