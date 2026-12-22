namespace GameAudio
{
    // Each one is a mixer group with its own volume. The mixer exposes it as "MasterVolume", "MusicVolume" and so on.
    public enum AudioChannel
    {
        Master,
        Music,
        Sfx,
        Ui
    }
}
