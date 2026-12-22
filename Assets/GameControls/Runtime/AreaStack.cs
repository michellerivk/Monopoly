using System.Collections.Generic;

namespace GameControls
{
    // Everything that is open. What opened last lies on top.
    internal sealed class AreaStack<T> where T : class
    {
        private readonly List<T> open = new List<T>();

        public T Top => open.Count > 0 ? open[open.Count - 1] : null;

        public void Open(T area)
        {
            open.Remove(area);
            open.Add(area);
        }

        public void Close(T area) => open.Remove(area);
    }
}
