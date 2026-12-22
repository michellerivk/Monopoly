namespace GameControls
{
    // Decides whether the next letter is a capital: at the start of a word, or when the player has asked for one.
    internal sealed class LetterCase
    {
        private readonly bool onlyCapitals;

        public LetterCase(bool onlyCapitals) => this.onlyCapitals = onlyCapitals;

        public bool IsCapital { get; private set; } = true;

        public void Switch() => IsCapital = onlyCapitals || !IsCapital;

        // The text has changed.
        public void Follow(string text) => IsCapital = onlyCapitals || text.Length == 0 || text[text.Length - 1] == ' ';
    }
}
