namespace Heyaria.Rules
{
    /// <summary>引き渡しのお礼にもらう家具。</summary>
    public sealed class Gift
    {
        /// <param name="furniture">足したりしまったりできる家具。</param>
        /// <param name="words">渡すときのセリフ。</param>
        public Gift(Furniture furniture, string words)
        {
            if (!furniture.IsAccessory) throw new RoomDataException($"お礼にできるのは limit のある家具だけです（今の値: {furniture.Id}）", "furniture");

            Furniture = furniture;
            Words = words;
        }

        public Furniture Furniture { get; }

        public string Words { get; }
    }
}
