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

    /// <summary>部屋 1 つの依頼。</summary>
    public sealed class ResidentRequest
    {
        private const int MaxRemarks = 3;
        private const int MaxMoodThanks = 2;
        private const int MaxResidents = 2;
        private const string Everyone = "ふたり";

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
        /// <param name="room">飾る部屋。</param>
        /// <param name="residents">2 人以上で暮らすなら、その人たち。1 人なら空。</param>
        /// <param name="stays">引き渡したあとに見せたい過ごし方。先に書いたものから見せる。</param>
        /// <param name="styleId">始まりの雰囲気の ID。省くと、一覧の先頭の雰囲気になる。</param>
        public ResidentRequest(string id, string name, string title, string letter, IEnumerable<Wish> wishes,
            string greeting, string greetingForAll, SpeechLines remarks, string closing, Gift gift = null, IEnumerable<string> opensAfter = null, FollowUp continues = null,
            Room room = null, IEnumerable<Resident> residents = null, IEnumerable<StayWish> stays = null, string styleId = null)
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
            Greeting = greeting;
            this.greetingForAll = greetingForAll;
            this.remarks = remarks;
            this.closing = closing;
            Gift = gift;
            OpensAfter = (opensAfter ?? Enumerable.Empty<string>()).ToList().AsReadOnly();
            Continues = continues;
            Room = room;
            Residents = (residents ?? Enumerable.Empty<Resident>()).ToList().AsReadOnly();
            Stays = (stays ?? Enumerable.Empty<StayWish>()).ToList().AsReadOnly();
            StyleId = styleId;
            Mood = Wishes.FirstOrDefault(wish => wish.Mood != null);
            if (Wishes.Count(wish => wish.Mood != null) > 1) throw new RoomDataException("「おまかせ」の希望は 1 つまでにしてください", "wishes");
            if (continues != null && styleId != null) throw new RoomDataException("つづきの依頼は前の部屋の雰囲気で始まるので、書かないでください", "style");
            RequireEveryoneWishes();
            RequireKnownStays();
        }

        public string Id { get; }

        public string Name { get; }

        public string Title { get; }

        public string Letter { get; }

        /// <summary>部屋に入ってきたときの挨拶。</summary>
        public string Greeting { get; }

        public IReadOnlyList<Wish> Wishes { get; }

        /// <summary>初めて引き渡したときのお礼。無ければ null。</summary>
        public Gift Gift { get; }

        /// <summary>この依頼が開く前に、引き渡しておく依頼の ID。</summary>
        public IReadOnlyList<string> OpensAfter { get; }

        /// <summary>前に引き渡した部屋とのつながり。最初の配置から始まる依頼なら null。</summary>
        public FollowUp Continues { get; }

        /// <summary>飾る部屋。</summary>
        public Room Room { get; }

        /// <summary>いっしょに暮らす人たち。1 人で暮らすなら空。</summary>
        public IReadOnlyList<Resident> Residents { get; }

        /// <summary>引き渡したあとに見せたい過ごし方。</summary>
        public IReadOnlyList<StayWish> Stays { get; }

        /// <summary>始まりの雰囲気の ID。決めていなければ null。</summary>
        public string StyleId { get; }

        /// <summary>「おまかせ」の希望。無ければ null。</summary>
        public Wish Mood { get; }

        /// <summary>だれの希望か。1 人で暮らす依頼なら null。</summary>
        public string OwnerOf(Wish wish) => wish.From ?? (Residents.Count > 0 ? Everyone : null);

        /// <summary>希望の文。2 人で暮らすなら、だれの希望かを前に付ける。</summary>
        public string TextOf(Wish wish)
        {
            var owner = OwnerOf(wish);
            return owner == null ? wish.Text : $"{owner}: {wish.Text}";
        }

        /// <summary>この人だけの希望が、すべてかなっているか。</summary>
        /// <param name="resident">いっしょに暮らす人。</param>
        /// <param name="granted">かなった希望。</param>
        public bool IsHappy(Resident resident, IReadOnlyList<Wish> granted) => Wishes.Where(wish => wish.From == resident.Name).All(granted.Contains);

        /// <summary>かなっている希望。重なって赤い家具は、置いていないものとして確かめる。</summary>
        public IReadOnlyList<Wish> GrantedIn(RoomLayout layout)
        {
            var sound = PlacementRules.WithoutOverlapping(layout);
            return Wishes.Where(wish => wish.IsGranted(layout) && (sound == layout || wish.IsGranted(sound))).ToList();
        }

        public HandOverState HandOverStateOf(RoomLayout layout)
        {
            if (!Wishes.Where(wish => wish.IsRequired).All(GrantedIn(layout).Contains)) return HandOverState.WishesLeft;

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
            return new[] { GreetingFor(granted) }
                .Concat(memories)
                .Concat(MoodWordsFor(layout, granted))
                .Concat(granted.Where(wish => wish != Mood).SelectMany(wish => wish.Thanks.Matching(layout).Take(1)))
                .Concat(remarks.Matching(layout).Take(MaxRemarks))
                .Append(closing)
                .ToList().AsReadOnly();
        }

        // 結果の画面は初めの数行だけを見せるので、飾った手ごたえの分かる言葉を先にする
        private IEnumerable<string> MoodWordsFor(RoomLayout layout, IReadOnlyList<Wish> granted)
        {
            if (Mood == null) return Enumerable.Empty<string>();

            return granted.Contains(Mood) ? Mood.Thanks.Matching(layout).Take(MaxMoodThanks) : new[] { Mood.Mood.Unmet };
        }

        private string GreetingFor(IReadOnlyList<Wish> granted)
        {
            if (granted.Count == Wishes.Count) return greetingForAll;

            var happy = Residents.Where(resident => IsHappy(resident, granted)).ToList();
            return happy.Count == 1 ? happy[0].HappyGreeting : Greeting;
        }

        private void RequireKnownStays()
        {
            var lost = Stays.FirstOrDefault(stay => stay.WishId != null && Wishes.All(wish => wish.Id != stay.WishId));
            if (lost != null) throw new RoomDataException($"知らない希望の ID \"{lost.WishId}\" です", "stays");
            if (Stays.Any(stay => stay.Who == null ? Residents.Count > 0 : Residents.All(resident => resident.Name != stay.Who))) throw new RoomDataException("who は、residents の名前にしてください。1 人の依頼では書かないでください", "stays");
        }

        private void RequireEveryoneWishes()
        {
            if (Residents.Count != 0 && Residents.Count != MaxResidents) throw new RoomDataException($"いっしょに暮らす人は {MaxResidents} 人にしてください", "residents");

            UniqueIds.ToDictionary(Residents, resident => resident.Name, "residents", "name");
            var stranger = Wishes.FirstOrDefault(wish => wish.From != null && Residents.All(resident => resident.Name != wish.From));
            if (stranger != null) throw new RoomDataException($"希望 \"{stranger.Id}\" の from は、residents の名前にしてください（今の値: {stranger.From}）", "wishes");

            var silent = Residents.FirstOrDefault(resident => Wishes.All(wish => wish.From != resident.Name));
            if (silent != null) throw new RoomDataException($"{silent.Name} の希望を 1 つ以上書いてください", "wishes");
        }
    }
}
