namespace GameControls
{
    // A text that is typed key by key. The first key replaces the old text, as if all of it were marked.
    internal sealed class KeyText
    {
        private readonly int longest;
        private bool isMarked = true;

        // 0 allows any length.
        public KeyText(string text, int longest)
        {
            Value = text ?? string.Empty;
            this.longest = longest;
        }

        public string Value { get; private set; }

        public void Add(string key)
        {
            string next = isMarked ? key : Value + key;
            isMarked = false;
            if (longest <= 0 || next.Length <= longest) Value = next;
        }

        public void Erase()
        {
            Value = isMarked || Value.Length == 0 ? string.Empty : Value.Substring(0, Value.Length - 1);
            isMarked = false;
        }
    }
}
