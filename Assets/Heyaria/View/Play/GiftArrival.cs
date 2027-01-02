using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;

namespace Heyaria.View
{
    /// <summary>新しく届いたお礼と、それで開いた依頼、つづきの手紙。</summary>
    public sealed class GiftArrival
    {
        /// <param name="givers">お礼をくれた依頼。</param>
        /// <param name="opened">新しく選べるようになった依頼。</param>
        /// <param name="letters">前に引き渡した人から届いた、つづきの依頼。</param>
        public GiftArrival(IEnumerable<ResidentRequest> givers, IEnumerable<ResidentRequest> opened, IEnumerable<ResidentRequest> letters = null)
        {
            Givers = givers.ToList().AsReadOnly();
            Opened = opened.ToList().AsReadOnly();
            Letters = (letters ?? Enumerable.Empty<ResidentRequest>()).ToList().AsReadOnly();
        }

        public static GiftArrival None { get; } = new GiftArrival(Enumerable.Empty<ResidentRequest>(), Enumerable.Empty<ResidentRequest>());

        public IReadOnlyList<ResidentRequest> Givers { get; }

        public IReadOnlyList<ResidentRequest> Opened { get; }

        /// <summary>前に引き渡した人から届いた、つづきの依頼。</summary>
        public IReadOnlyList<ResidentRequest> Letters { get; }

        public bool IsEmpty => Givers.Count == 0 && Opened.Count == 0 && Letters.Count == 0;
    }
}
