using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class CheckpointAssemblyTests
    {
        [Test]
        public void JsonCheckpointsCompileInAnEngineIndependentAssembly()
        {
            var assembly = typeof(JsonCheckpointStore).Assembly;
            string[] references = assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();

            Assert.That(assembly.GetName().Name, Is.EqualTo("Monopoly.Infrastructure"));
            Assert.That(typeof(JsonCheckpointCodec).Assembly, Is.SameAs(assembly));
            Assert.That(typeof(ISaveSystem).Assembly.GetName().Name, Is.EqualTo("Monopoly.Application"));
            Assert.That(references, Does.Contain("Monopoly.Application"));
            Assert.That(references, Does.Contain("Monopoly.Domain"));
            Assert.That(references.Any(name => name.StartsWith("Unity") || name.StartsWith("Photon") ||
                name == "Fusion.Runtime" || name.StartsWith("Assembly-CSharp")), Is.False);
        }
    }
}
