namespace Heyaria.Rules
{
    /// <summary>いっしょに暮らす人のうちの 1 人。</summary>
    public sealed class Resident
    {
        /// <param name="name">名前。</param>
        /// <param name="happyGreeting">この人の希望だけがすべてかなったときの、最初のセリフ。</param>
        public Resident(string name, string happyGreeting)
        {
            Name = name;
            HappyGreeting = happyGreeting;
        }

        /// <summary>名前。希望の持ち主を書くのにも使う。</summary>
        public string Name { get; }

        internal string HappyGreeting { get; }
    }
}
