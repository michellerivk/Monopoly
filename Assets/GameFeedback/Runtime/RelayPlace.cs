namespace GameFeedback
{
    // Where one item of a relay is: on a stop, or on its way from one stop to the next.
    internal readonly struct RelayPlace
    {
        public RelayPlace(int from, int to, float progress, float travelled, int landings)
        {
            From = from;
            To = to;
            Progress = progress;
            Travelled = travelled;
            Landings = landings;
        }

        public int From { get; }
        public int To { get; }

        // Of the current hop, from 0 to 1.
        public float Progress { get; }

        // 0 on a post and 1 from the second stop on, to change the size.
        public float Travelled { get; }

        // How often the item has touched down so far.
        public int Landings { get; }
    }
}
