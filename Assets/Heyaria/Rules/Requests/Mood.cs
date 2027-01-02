namespace Heyaria.Rules
{
    /// <summary>「おまかせ」の希望に添える、住む人の言葉。かなえ方は、飾る人が自由に選ぶ。</summary>
    public sealed class Mood
    {
        /// <param name="invite">かなえずに引き渡そうとしたときに、もう少し飾るかを誘う言葉。</param>
        /// <param name="unmet">かなえずに引き渡したときのセリフ。失敗と感じさせない文にする。</param>
        public Mood(string invite, string unmet)
        {
            Invite = invite;
            Unmet = unmet;
        }

        public string Invite { get; }

        public string Unmet { get; }
    }
}
