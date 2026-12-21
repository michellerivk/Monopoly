using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Monopoly.MigrationTest
{
    // Stands in for MatchSnapshot: ordered by epoch, then revision, and about the size of a nine-player match.
    internal sealed class MigrationTestSnapshot
    {
        public const int TypicalSize = 7 * 1024;
        private const int HashSize = 32;

        public MigrationTestSnapshot(int epoch, int revision, IEnumerable<string> seats)
        {
            Epoch = epoch;
            Revision = revision;
            Seats = Array.AsReadOnly(seats.ToArray());
        }

        public int Epoch { get; }
        public int Revision { get; }
        public IReadOnlyList<string> Seats { get; }

        public bool IsNewerThan(MigrationTestSnapshot other) =>
            other == null || Epoch > other.Epoch || (Epoch == other.Epoch && Revision > other.Revision);

        public byte[] Encode(int size = TypicalSize)
        {
            using MemoryStream stream = new();
            using (BinaryWriter writer = new(stream))
            {
                writer.Write(Epoch);
                writer.Write(Revision);
                writer.Write(Seats.Count);
                foreach (string seat in Seats) writer.Write(seat);
                writer.Write(new byte[Math.Max(0, size - (int)stream.Position)]);
            }

            byte[] body = stream.ToArray();
            return Hash(body).Concat(body).ToArray();
        }

        public static bool TryDecode(byte[] data, out MigrationTestSnapshot snapshot)
        {
            snapshot = null;
            if (data == null || data.Length <= HashSize) return false;

            byte[] body = data.Skip(HashSize).ToArray();
            if (!Hash(body).SequenceEqual(data.Take(HashSize))) return false;

            using BinaryReader reader = new(new MemoryStream(body));
            int epoch = reader.ReadInt32();
            int revision = reader.ReadInt32();
            string[] seats = new string[reader.ReadInt32()];
            for (int index = 0; index < seats.Length; index++) seats[index] = reader.ReadString();
            snapshot = new MigrationTestSnapshot(epoch, revision, seats);
            return true;
        }

        public static string HashToken(byte[] token) => token == null ? null : Convert.ToBase64String(Hash(token));

        private static byte[] Hash(byte[] data)
        {
            using SHA256 algorithm = SHA256.Create();
            return algorithm.ComputeHash(data);
        }
    }
}
