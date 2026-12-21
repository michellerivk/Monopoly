using System;

namespace Monopoly.MigrationTest
{
    internal sealed class MigrationTestOptions
    {
        public string Room { get; private set; }
        public string Peer { get; private set; }
        public string OutputFolder { get; private set; }
        public HostLoss Loss { get; private set; }
        public bool UsesNetworkObject { get; private set; }
        public bool IsFirstHost => Peer == "host";

        public static MigrationTestOptions FromCommandLine()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            string room = Read(arguments, "-room");
            string peer = Read(arguments, "-peer");
            string output = Read(arguments, "-out");
            if (room == null || peer == null || output == null || !Enum.TryParse(Read(arguments, "-loss"), true, out HostLoss loss))
                return null;

            return new MigrationTestOptions
            {
                Room = room,
                Peer = peer,
                OutputFolder = output,
                Loss = loss,
                UsesNetworkObject = Read(arguments, "-variant") == "object"
            };
        }

        private static string Read(string[] arguments, string name)
        {
            int index = Array.IndexOf(arguments, name);
            return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
        }
    }
}
