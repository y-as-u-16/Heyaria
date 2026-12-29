namespace Heyaria.View
{
    /// <summary>効果音を鳴らす場面。</summary>
    public enum SoundKind
    {
        Lift,
        PlaceWood,
        PlaceCloth,
        Turn,

        /// <summary>置けない、または回せない。</summary>
        Refuse,

        /// <summary>希望がかなった。</summary>
        Wish,
        HandOver,

        /// <summary>お礼が届いた。</summary>
        Gift,

        /// <summary>新しい依頼が開いた。</summary>
        Opened,
    }
}
