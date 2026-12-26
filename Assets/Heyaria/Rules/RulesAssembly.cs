using System.Reflection;

namespace Heyaria.Rules
{
    /// <summary>ルール用アセンブリを指す目印。</summary>
    public static class RulesAssembly
    {
        public static Assembly Value => typeof(RulesAssembly).Assembly;
    }
}
