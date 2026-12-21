using Fusion;

namespace Monopoly.MigrationTest
{
    // The one small NetworkObject under evaluation. It sits in its own scene, so nothing is instantiated by code.
    public sealed class MigrationStateObject : NetworkBehaviour
    {
        [Networked] public int Epoch { get; set; }
        [Networked] public int Revision { get; set; }

        public bool IsReady => Object != null && Object.IsValid;
    }
}
