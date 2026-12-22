using TMPro;

namespace GameControls
{
    // Keys on the screen, for typing with a controller.
    internal interface ITextKeys
    {
        bool Fits(TMP_InputField field);

        void Open(TMP_InputField field);
    }
}
