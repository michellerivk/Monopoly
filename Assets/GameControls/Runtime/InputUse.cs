namespace GameControls
{
    // What the player touched in one frame.
    public readonly struct InputUse
    {
        public InputUse(bool controller, bool keyboard, bool mouse)
        {
            Controller = controller;
            Keyboard = keyboard;
            Mouse = mouse;
        }

        public bool Controller { get; }
        // Only the keys that also move through the menus: arrows, WASD, Enter and Escape.
        public bool Keyboard { get; }
        public bool Mouse { get; }

        // Decides whether the selection is shown. The letters of a name must not count as moving.
        internal bool ShowsSelection(bool before, bool isTyping)
        {
            if (Controller || (Keyboard && !isTyping)) return true;
            return before && !Mouse;
        }
    }
}
