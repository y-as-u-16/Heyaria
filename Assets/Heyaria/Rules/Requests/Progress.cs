using System;
using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>引き渡した依頼から決まる、使える家具の数と、開いている依頼。</summary>
    public sealed class Progress
    {
        private readonly IReadOnlyList<ResidentRequest> requests;
        private readonly HashSet<string> handedOver;

        /// <param name="requests">すべての依頼。</param>
        /// <param name="handedOverIds">引き渡した依頼の ID。同じものが何度あってもよい。</param>
        public Progress(IReadOnlyList<ResidentRequest> requests, IEnumerable<string> handedOverIds)
        {
            this.requests = requests;
            handedOver = new HashSet<string>(handedOverIds);
        }

        /// <summary>部屋に置ける数。お礼でもらう家具は、もらった数になる。</summary>
        public int LimitOf(Furniture furniture)
        {
            var givers = requests.Where(request => request.Gift?.Furniture.Id == furniture.Id).ToList();
            return givers.Count == 0 ? furniture.Limit : Math.Min(furniture.Limit, givers.Count(HasHandedOver));
        }

        /// <summary>依頼が開くまでに、あと引き渡す依頼。もう開いていれば空。</summary>
        public IReadOnlyList<ResidentRequest> WaitingFor(ResidentRequest request)
        {
            return requests.Where(other => request.OpensAfter.Contains(other.Id) && !HasHandedOver(other)).ToList();
        }

        private bool HasHandedOver(ResidentRequest request) => handedOver.Contains(request.Id);
    }
}
