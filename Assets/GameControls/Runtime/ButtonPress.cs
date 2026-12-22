using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameControls
{
    // Presses a button that is not selected, with the same sound and movement as any other press.
    internal static class ButtonPress
    {
        public static bool CanPress(Button button) => button != null && button.isActiveAndEnabled && button.IsInteractable();

        public static void Press(Button button) =>
            ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }
}
