using UnityEngine;

namespace Heyaria.View
{
    /// <summary>部屋の中に立つ人の目の位置と向き。動かすと新しい値を返す。</summary>
    public sealed class EyeCamera
    {
        /// <summary>目の高さ。家具の背が上から見やすいように低く作ってあるので、実際の身長より低くして大きさを合わせる。</summary>
        public const float Height = 2.35f;

        /// <summary>壁や家具のすぐ近くに立っても、その中が透けて見えない近さ。</summary>
        public const float NearClip = 0.05f;

        public const float MinPitch = -50f;
        public const float MaxPitch = 65f;

        private const float StartPitch = 6f;

        // 縦長の画面は左右が狭いので、広く写す
        private const float PortraitFieldOfView = 68f;
        private const float LandscapeFieldOfView = 58f;
        private const float DegreesPerScreen = 110f;

        private readonly Vector2 screen;
        private readonly float pitch;

        /// <param name="spot">立つ場所。間取りの X と Y。</param>
        /// <param name="yaw">向き。0 で間取りの上、90 で右。</param>
        /// <param name="screen">画面の大きさ。</param>
        public EyeCamera(Vector2 spot, float yaw, Vector2 screen)
            : this(spot, yaw, StartPitch, screen)
        {
        }

        private EyeCamera(Vector2 spot, float yaw, float pitch, Vector2 screen)
        {
            this.screen = screen;
            this.pitch = Mathf.Clamp(pitch, MinPitch, MaxPitch);
            Spot = spot;
            Yaw = Mathf.Repeat(yaw, 360f);
            Position = new Vector3(spot.x, Height, -spot.y);
            Rotation = Quaternion.Euler(this.pitch, Yaw, 0f);
        }

        /// <summary>立っている場所。間取りの X と Y。</summary>
        public Vector2 Spot { get; }

        public float Yaw { get; }

        public Vector3 Position { get; }

        public Quaternion Rotation { get; }

        /// <summary>縦の画角（度）。</summary>
        public float FieldOfView => screen.x > screen.y ? LandscapeFieldOfView : PortraitFieldOfView;

        public EyeCamera MovedTo(Vector2 newSpot) => new EyeCamera(newSpot, Yaw, pitch, screen);

        public EyeCamera Resized(Vector2 newScreen) => new EyeCamera(Spot, Yaw, pitch, newScreen);

        /// <summary>指の動きに景色がついてくる向きに見回す。</summary>
        public EyeCamera Looked(Vector2 movement)
        {
            var degrees = movement * (DegreesPerScreen / Mathf.Min(screen.x, screen.y));
            return new EyeCamera(Spot, Yaw - degrees.x, pitch + degrees.y, screen);
        }

        /// <summary>画面のその場所から、奥へまっすぐ伸びる線。</summary>
        public Ray RayAt(Vector2 position) => ScreenRay.At(position, screen, FieldOfView, Position, Rotation);
    }
}
