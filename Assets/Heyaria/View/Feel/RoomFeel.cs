using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>部屋で起きたことに、音と振動を付ける。</summary>
    internal sealed class RoomFeel
    {
        /// <summary>希望がかなう音を、家具を置く音から離す秒数。</summary>
        public const float WishDelay = 0.14f;

        private const float GiftDelayAfterHandOver = 1.8f;
        private const float GiftDelay = 0.5f;
        private const float OpenedDelayAfterGift = 1.2f;

        // 低くしすぎると、iPhone のスピーカーで聞こえない
        private const float SmallPitch = 1.12f;
        private const float LargePitch = 0.88f;
        private const float LargeArea = 16f;

        private readonly ISounds sounds;
        private readonly IHaptics haptics;
        private readonly FeelSettings settings;

        public RoomFeel(ISounds sounds, IHaptics haptics, FeelSettings settings)
        {
            this.sounds = sounds;
            this.haptics = haptics;
            this.settings = settings;
        }

        public void Listen(RoomController controller, RequestGuide guide, RoomMenu menu)
        {
            Listen(controller);
            guide.WishGranted += GrantWish;
            menu.FeelSwitched += Sample;
        }

        internal void Listen(RoomController controller)
        {
            controller.Lifted += item => Play(SoundKind.Lift, PitchOf(item.Furniture));
            controller.PutDown += item =>
            {
                if (controller.Problems.HasFurniture(item.Id)) Refuse();
                else Place(item.Furniture);
            };
            controller.Turned += item => Play(SoundKind.Turn, PitchOf(item.Furniture));
            controller.TurnRefused += _ => Refuse();
            controller.AddRefused += Refuse;
            controller.Restored += () =>
            {
                Play(SoundKind.Turn);
                Play(HapticKind.Place);
            };
        }

        internal void GrantWish()
        {
            Play(SoundKind.Wish, 1f, WishDelay);
            Play(HapticKind.Wish);
        }

        public void HandOver(GiftArrival arrival)
        {
            Play(SoundKind.HandOver);
            ReceiveGifts(arrival, GiftDelayAfterHandOver);
        }

        public void ReceiveGifts(GiftArrival arrival) => ReceiveGifts(arrival, GiftDelay);

        /// <summary>入れ直した音か振動を、試しに出す。</summary>
        internal void Sample(Feel feel)
        {
            if (feel == Feel.Sound) Play(SoundKind.PlaceWood);
            if (feel == Feel.Haptics) Play(HapticKind.Place);
        }

        /// <summary>大きい家具ほど低い。</summary>
        internal static float PitchOf(Furniture furniture) => Mathf.Lerp(SmallPitch, LargePitch, (furniture.Width * furniture.Depth - 1f) / (LargeArea - 1f));

        private void ReceiveGifts(GiftArrival arrival, float delay)
        {
            if (arrival.Givers.Count > 0) Play(SoundKind.Gift, 1f, delay);
            if (arrival.Opened.Count > 0 || arrival.Letters.Count > 0) Play(SoundKind.Opened, 1f, arrival.Givers.Count > 0 ? delay + OpenedDelayAfterGift : delay);
        }

        private void Place(Furniture furniture)
        {
            Play(furniture.IsSoft ? SoundKind.PlaceCloth : SoundKind.PlaceWood, PitchOf(furniture));
            Play(HapticKind.Place);
        }

        private void Refuse()
        {
            Play(SoundKind.Refuse);
            Play(HapticKind.Refuse);
        }

        private void Play(SoundKind kind, float pitch = 1f, float delay = 0f)
        {
            if (settings.IsOn(Feel.Sound)) sounds.Play(kind, pitch, delay);
        }

        private void Play(HapticKind kind)
        {
            if (settings.IsOn(Feel.Haptics)) haptics.Play(kind);
        }
    }
}
