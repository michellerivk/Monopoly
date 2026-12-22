using System.Collections.Generic;

namespace GameControls
{
    // Everything that is open. The highest layer lies on top, and in one layer what opened last.
    internal sealed class AreaStack<T> where T : class
    {
        private readonly List<(T Area, int Layer)> open = new List<(T Area, int Layer)>();

        public T Top => open.Count > 0 ? open[open.Count - 1].Area : null;

        public void Open(T area, int layer)
        {
            Close(area);
            int place = open.Count;
            while (place > 0 && open[place - 1].Layer > layer) place--;
            open.Insert(place, (area, layer));
        }

        public void Close(T area) => open.RemoveAll(entry => entry.Area == area);
    }
}
