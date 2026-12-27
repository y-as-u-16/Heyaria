namespace Heyaria.Rules
{
    /// <summary>飾るときのお題。</summary>
    public sealed class Theme
    {
        public Theme(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Id { get; }

        public string Name { get; }
    }
}
