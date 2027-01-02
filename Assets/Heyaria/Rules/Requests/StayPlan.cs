using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>住む人の過ごし方。</summary>
    public enum StayKind
    {
        /// <summary>立ち止まってながめる。</summary>
        Look,
        Sit,
        Sleep,
        Yoga,
        Dance,
    }

    /// <summary>引き渡したあとに見せたい過ごし方 1 つ。置き方によっては、できないこともある。</summary>
    public sealed class StayWish
    {
        /// <param name="kind">過ごし方。</param>
        /// <param name="at">過ごす家具。窓か、空いた床なら null。</param>
        /// <param name="wishId">かなっていれば見せる希望。いつでも見せるなら null。</param>
        /// <param name="who">2 人で暮らすなら、だれが過ごすか。1 人なら null。</param>
        /// <param name="say">過ごしながら言うひと言。何も言わないなら null。</param>
        public StayWish(StayKind kind, Furniture at, string wishId = null, string who = null, string say = null)
        {
            Kind = kind;
            At = at;
            WishId = wishId;
            Who = who;
            Say = say;
        }

        public StayKind Kind { get; }

        public Furniture At { get; }

        public string WishId { get; }

        public string Who { get; }

        public string Say { get; }
    }

    /// <summary>過ごす場所 1 つと、そこまでの道順。</summary>
    public sealed class Stay
    {
        internal Stay(StayKind kind, IReadOnlyList<GridPoint> route, double x, double y, double faceX, double faceY, PlacedFurniture item = null, string say = null)
        {
            Kind = kind;
            Route = route;
            X = x;
            Y = y;
            FaceX = faceX;
            FaceY = faceY;
            Item = item;
            Say = say;
        }

        public StayKind Kind { get; }

        /// <summary>前にいた所から歩くマス。先頭は前にいたマス、最後は過ごす場所の手前に立つマス。</summary>
        public IReadOnlyList<GridPoint> Route { get; }

        /// <summary>過ごす点の、間取りの X。マスの中央は、マスの X に 0.5 を足した値。</summary>
        public double X { get; }

        public double Y { get; }

        /// <summary>体を向ける向き。眠るときは、頭から足への向き。</summary>
        public double FaceX { get; }

        public double FaceY { get; }

        /// <summary>座るか眠る家具。床の上で過ごすなら null。</summary>
        public PlacedFurniture Item { get; }

        /// <summary>過ごしながら言うひと言。何も言わないなら null。</summary>
        public string Say { get; }

        internal Stay Saying(string say) => new Stay(Kind, Route, X, Y, FaceX, FaceY, Item, say);
    }

    /// <summary>1 人が部屋に入ってから過ごす場所の並び。</summary>
    public sealed class ResidentStay
    {
        internal ResidentStay(string who, IEnumerable<Stay> stays, ISet<GridPoint> avoided)
        {
            Who = who;
            Avoided = avoided.ToList().AsReadOnly();
            Stays = stays.ToList().AsReadOnly();
        }

        /// <summary>2 人で暮らすなら名前。1 人なら null。</summary>
        public string Who { get; }

        /// <summary>1 つ以上ある。</summary>
        public IReadOnlyList<Stay> Stays { get; }

        /// <summary>立てても、通らない床。クッションと、先に落ち着いた人のいる所。</summary>
        public IReadOnlyList<GridPoint> Avoided { get; }
    }
}
