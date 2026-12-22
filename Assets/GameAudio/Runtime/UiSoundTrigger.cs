using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameAudio
{
    // Makes a button or toggle audible. The sounds come from the nearest UiSounds above it.
    [DisallowMultipleComponent]
    public sealed class UiSoundTrigger : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerClickHandler,
        ISubmitHandler
    {
        private Selectable control;
        private UiSounds sounds;
        private bool couldBeUsed;

        // Looked up on first use, because code can add this before the button, and rows can join a window later.
        private Selectable Control => control != null ? control : control = GetComponent<Selectable>();
        private UiSounds Sounds => sounds != null ? sounds : sounds = GetComponentInParent<UiSounds>(true);

        public void OnPointerEnter(PointerEventData pointer)
        {
            // An invisible button, such as the area around a dialog, does not react to the pointer.
            if (pointer.dragging || !Control.IsInteractable() || Control.transition == Selectable.Transition.None) return;
            if (Sounds != null) Sounds.PlayHover();
        }

        // The click itself can disable the button, so this is decided before it.
        public void OnPointerDown(PointerEventData pointer) => couldBeUsed = Control.IsInteractable();

        public void OnPointerClick(PointerEventData pointer)
        {
            if (pointer.button != PointerEventData.InputButton.Left || Sounds == null) return;

            if (couldBeUsed) Sounds.PlayClick();
            else Sounds.PlayDisabled();
        }

        public void OnSubmit(BaseEventData input)
        {
            if (Control.IsInteractable() && Sounds != null) Sounds.PlayClick();
        }
    }
}
