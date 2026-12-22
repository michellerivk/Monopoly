using System;
using System.IO;

namespace Monopoly.Tests
{
    internal sealed class CheckpointTestFiles : IDisposable
    {
        private readonly string directory = Path.Combine(Path.GetTempPath(), "monopoly-checkpoint-" + Guid.NewGuid().ToString("N"));

        public CheckpointTestFiles() => Directory.CreateDirectory(directory);

        public string Primary => Path.Combine(directory, "game.json");
        public string Backup => Primary + ".previous";

        public void Dispose()
        {
            foreach (string file in Directory.EnumerateFiles(directory)) File.Delete(file);
            Directory.Delete(directory);
        }
    }
}
