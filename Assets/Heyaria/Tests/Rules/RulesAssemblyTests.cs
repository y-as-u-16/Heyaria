using System;
using System.Linq;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    public class RulesAssemblyTests
    {
        [Test]
        public void ルール用アセンブリの名前はHeyariaRulesである()
        {
            Assert.That(RulesAssembly.Value.GetName().Name, Is.EqualTo("Heyaria.Rules"));
        }

        [Test]
        public void ルール用アセンブリはUnityを参照しない()
        {
            var unityReferences = RulesAssembly.Value.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("Unity", StringComparison.Ordinal));

            Assert.That(unityReferences, Is.Empty);
        }
    }
}
