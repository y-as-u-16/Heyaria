using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>新しく届いたお礼と、それで開いた依頼。</summary>
    public sealed class GiftArrival
    {
        /// <param name="givers">お礼をくれた依頼。</param>
        /// <param name="opened">新しく選べるようになった依頼。</param>
        public GiftArrival(IEnumerable<ResidentRequest> givers, IEnumerable<ResidentRequest> opened)
        {
            Givers = givers.ToList().AsReadOnly();
            Opened = opened.ToList().AsReadOnly();
        }

        public static GiftArrival None { get; } = new GiftArrival(Enumerable.Empty<ResidentRequest>(), Enumerable.Empty<ResidentRequest>());

        public IReadOnlyList<ResidentRequest> Givers { get; }

        public IReadOnlyList<ResidentRequest> Opened { get; }

        public bool IsEmpty => Givers.Count == 0 && Opened.Count == 0;
    }
}
