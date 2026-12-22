using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class AudioAssemblyTests
    {
        private static readonly string[] Allowed = { "Unity", "System", "mscorlib", "netstandard" };

        [TestCase("GameAudio"), TestCase("GameAudio.Editor")]
        public void TheSoundSystemKnowsNothingAboutTheGame(string assembly)
        {
            string[] references = Assembly.Load(assembly).GetReferencedAssemblies().Select(reference => reference.Name).ToArray();

            Assert.That(references, Is.Not.Empty);
            Assert.That(references.Where(name => name != "GameAudio" && !Allowed.Any(name.StartsWith)), Is.Empty);
        }
    }
}
