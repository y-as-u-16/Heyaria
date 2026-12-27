using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    public class RulesAssemblyTests
    {
        private static readonly Assembly RulesAssembly = typeof(PlacementRules).Assembly;

        [Test]
        public void ルール用アセンブリの名前はHeyariaRulesである()
        {
            Assert.That(RulesAssembly.GetName().Name, Is.EqualTo("Heyaria.Rules"));
        }

        [Test]
        public void ルール用アセンブリはUnityを参照しない()
        {
            var unityReferences = RulesAssembly.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("Unity", StringComparison.Ordinal));

            Assert.That(unityReferences, Is.Empty);
        }
    }
}
