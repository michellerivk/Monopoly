using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class ControlsAssemblyTests
    {
        private static readonly string[] Allowed = { "Unity", "System", "mscorlib", "netstandard" };

        [TestCase("GameControls"), TestCase("GameControls.Editor")]
        public void TheControllerSupportKnowsNothingAboutTheGame(string assembly)
        {
            string[] references = Assembly.Load(assembly).GetReferencedAssemblies().Select(reference => reference.Name).ToArray();

            Assert.That(references, Is.Not.Empty);
            Assert.That(references.Where(name => name != "GameControls" && !Allowed.Any(name.StartsWith)), Is.Empty);
        }
    }
}
