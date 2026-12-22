using System;

namespace Monopoly.Tests
{
    internal sealed class RecordingCommandTransaction : ICommandTransaction
    {
        private int previous;

        public int Value { get; set; }
        public int Publications { get; private set; }
        public Action Observe { get; set; }

        public void Begin() => previous = Value;
        public void Rollback() => Value = previous;

        public void Publish()
        {
            Publications++;
            Observe?.Invoke();
        }
    }
}
