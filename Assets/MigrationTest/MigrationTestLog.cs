using System;
using System.IO;
using UnityEngine;

namespace Monopoly.MigrationTest
{
    // Writes each step immediately, so the file survives a killed process.
    internal sealed class MigrationTestLog : IDisposable
    {
        private readonly StreamWriter writer;
        private readonly string peer;

        public MigrationTestLog(MigrationTestOptions options)
        {
            peer = options.Peer;
            Directory.CreateDirectory(options.OutputFolder);
            writer = new StreamWriter(Path.Combine(options.OutputFolder, peer + ".jsonl")) { AutoFlush = true };
        }

        public void Write(string step, MigrationTestSnapshot state, int players, string info = "") =>
            writer.WriteLine(JsonUtility.ToJson(new MigrationTestEntry
            {
                time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                peer = peer,
                step = step,
                epoch = state?.Epoch ?? 0,
                revision = state?.Revision ?? 0,
                players = players,
                info = info
            }));

        public void Dispose() => writer.Dispose();
    }
}
