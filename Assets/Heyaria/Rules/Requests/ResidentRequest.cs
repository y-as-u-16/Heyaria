using System.Collections.Generic;
using System.Linq;

namespace Heyaria.Rules
{
    /// <summary>引き渡せるか、何が足りないか。</summary>
    public enum HandOverState
    {
        Ready,

        /// <summary>必ずかなえる希望が残っている。</summary>
        WishesLeft,

        /// <summary>重なっている家具か、通れない所がある。</summary>
        RoomInTrouble,
    }

    /// <summary>住む人 1 人の依頼。</summary>
    public sealed class ResidentRequest
    {
        private const int MaxRemarks = 2;

        private readonly string greeting;
        private readonly string greetingForAll;
        private readonly SpeechLines remarks;
        private readonly string closing;

        /// <param name="id">ID。保存するファイルの名前にも使う。</param>
        /// <param name="name">住む人の名前。</param>
        /// <param name="title">どんな部屋の依頼か。写真にも入れる。</param>
        /// <param name="letter">依頼の手紙。</param>
        /// <param name="wishes">希望。必ずかなえるものを 1 つ以上含める。</param>
        /// <param name="greeting">引き渡したときの、最初のセリフ。</param>
        /// <param name="greetingForAll">すべての希望をかなえて引き渡したときの、最初のセリフ。</param>
        /// <param name="remarks">希望とは別に、置き方に気づいて言うセリフ。</param>
        /// <param name="closing">最後のセリフ。</param>
        /// <param name="gift">初めて引き渡したときのお礼。無ければ null。</param>
        /// <param name="opensAfter">この依頼が開く前に、引き渡しておく依頼の ID。省くと最初から開いている。</param>
        /// <param name="continues">前に引き渡した部屋から始まるなら、そのつながり。最初の配置から始まるなら null。</param>
        public ResidentRequest(string id, string name, string title, string letter, IEnumerable<Wish> wishes,
            string greeting, string greetingForAll, SpeechLines remarks, string closing, Gift gift = null, IEnumerable<string> opensAfter = null, FollowUp continues = null)
        {
            Id = id;
            Name = name;
            Title = title;
            Letter = letter;
            Wishes = wishes.ToList().AsReadOnly();
            if (continues?.RequestId == id) throw new RoomDataException("自分より前の依頼を書いてください", "continues.request");
            if (continues != null && !(opensAfter ?? Enumerable.Empty<string>()).Contains(continues.RequestId)) throw new RoomDataException("opensAfter にも同じ ID を書いてください", "continues.request");
            UniqueIds.ToDictionary(Wishes, wish => wish.Id, "wishes");
            if (!Wishes.Any(wish => wish.IsRequired)) throw new RoomDataException("required が true の希望を 1 つ以上書いてください", "wishes");
            this.greeting = greeting;
            this.greetingForAll = greetingForAll;
            this.remarks = remarks;
            this.closing = closing;
            Gift = gift;
            OpensAfter = (opensAfter ?? Enumerable.Empty<string>()).ToList().AsReadOnly();
            Continues = continues;
        }

        public string Id { get; }

        public string Name { get; }

        public string Title { get; }

        public string Letter { get; }

        public IReadOnlyList<Wish> Wishes { get; }

        /// <summary>初めて引き渡したときのお礼。無ければ null。</summary>
        public Gift Gift { get; }

        /// <summary>この依頼が開く前に、引き渡しておく依頼の ID。</summary>
        public IReadOnlyList<string> OpensAfter { get; }

        /// <summary>前に引き渡した部屋とのつながり。最初の配置から始まる依頼なら null。</summary>
        public FollowUp Continues { get; }

        public IReadOnlyList<Wish> GrantedIn(RoomLayout layout) => Wishes.Where(wish => wish.IsGranted(layout)).ToList();

        public HandOverState HandOverStateOf(RoomLayout layout)
        {
            if (!Wishes.Where(wish => wish.IsRequired).All(wish => wish.IsGranted(layout))) return HandOverState.WishesLeft;

            var report = PlacementRules.InspectAll(layout);
            return report.CanPlace && report.IsPassable ? HandOverState.Ready : HandOverState.RoomInTrouble;
        }

        /// <summary>引き渡したときのセリフ。かなえた希望と、実際の置き方で変わる。</summary>
        /// <param name="layout">引き渡す配置。</param>
        /// <param name="before">つづきの依頼なら、始めたときの配置。分からなければ null。</param>
        public IReadOnlyList<string> SpeechFor(RoomLayout layout, RoomLayout before = null)
        {
            var granted = GrantedIn(layout);
            var memories = Continues == null || before == null ? Enumerable.Empty<string>() : Continues.WordsFor(layout, before);
            return new[] { granted.Count == Wishes.Count ? greetingForAll : greeting }
                .Concat(memories)
                .Concat(granted.Select(wish => wish.Thanks.Matching(layout).First()))
                .Concat(remarks.Matching(layout).Take(MaxRemarks))
                .Append(closing)
                .ToList().AsReadOnly();
        }
    }
}
