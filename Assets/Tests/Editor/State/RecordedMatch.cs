using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;

namespace Monopoly.Tests
{
    // Writes down every state of a running match together with the update that led to it.
    internal sealed class RecordedMatch
    {
        private readonly List<(string State, MatchUpdate Update)> steps = new();

        public RecordedMatch(LocalGameSession game)
        {
            Start = game.CaptureSnapshot();
            game.Updated += update => steps.Add((Encode(game.CaptureSnapshot()), update));
        }

        public MatchSnapshot Start { get; }
        public IReadOnlyList<(string State, MatchUpdate Update)> Steps => steps;

        public static string Encode(MatchSnapshot snapshot)
        {
            using var stream = new MemoryStream();
            JsonCheckpointCodec.Write(stream, snapshot);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        public static MatchSnapshot Decode(string state)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(state));
            CheckpointLoadResult result = JsonCheckpointCodec.Read(stream);
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Snapshot;
        }
    }
}
