using System;

namespace Monopoly.MigrationTest
{
    [Serializable]
    internal sealed class MigrationTestEntry
    {
        public long time;
        public string peer;
        public string step;
        public int epoch;
        public int revision;
        public int players;
        public string info;
    }
}
