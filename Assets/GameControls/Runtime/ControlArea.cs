using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace GameControls
{
    // A window or card. While it is open and on top, a controller can only reach what is inside it.
    // A window inside another one has its own area, and its buttons belong only to that.
    [DisallowMultipleComponent]
    public sealed class ControlArea : MonoBehaviour
    {
        [SerializeField] private ControlStateSO state;
        [Tooltip("The first of these that can be used is selected until the player moves to something else.")]
        [SerializeField] private Selectable[] startingPoints;
        [Tooltip("Selects nothing while none of the starting points can be used.")]
        [SerializeField] private bool waitsForStart;
        [Tooltip("What the Back button of the controller presses. Empty: nothing.")]
        [SerializeField] private Button backButton;
        [Tooltip("Starts at the last choice when the area opens again.")]
        [SerializeField] private bool remembersChoice;

        private Selectable choice;

        public event Action WentBack;

        // Off while going back would lose something, such as the place in an online room.
        public bool CanGoBack { get; set; } = true;

        // Whether the Back button does anything here.
        public bool OffersBack => CanGoBack && (WentBack != null || ButtonPress.CanPress(backButton));

        public bool IsOnTop => state.TopArea == this;

        internal int Layer => CanvasLayer.Of(this);

        private void Awake()
        {
            if (state == null) throw new InvalidOperationException($"{name}'s control area has no control state.");
        }

        private void OnEnable() => state.Open(this, Layer);

        private void OnDisable()
        {
            state.Close(this);
            if (!remembersChoice) choice = null;
        }

        internal bool Allows(Selectable control) => control != null && control.isActiveAndEnabled &&
            control.IsInteractable() && control.navigation.mode != Navigation.Mode.None &&
            control.GetComponentInParent<ControlArea>() == this;

        // The player went to this control.
        internal void Choose(Selectable control) => choice = control;

        internal Selectable FindSelected()
        {
            if (Allows(choice)) return choice;

            choice = null;
            Selectable start = startingPoints.FirstOrDefault(Allows);
            return start != null || waitsForStart ? start : FindFirst();
        }

        internal Selectable FindFirst() => FindControls().FirstOrDefault();

        internal Selectable FindNeighbour(Selectable from, Vector2 direction, Func<Selectable, bool> canReach)
        {
            Selectable[] others = FindControls().Where(control => control != from && canReach(control)).ToArray();
            int found = DirectionSearch.Find(ScreenPlace.Of(from), direction, others.Select(ScreenPlace.Of).ToArray());
            return found == DirectionSearch.Nothing ? null : others[found];
        }

        internal void GoBack()
        {
            if (!CanGoBack) return;

            WentBack?.Invoke();
            if (ButtonPress.CanPress(backButton)) ButtonPress.Press(backButton);
        }

        private Selectable[] FindControls() => GetComponentsInChildren<Selectable>().Where(Allows).ToArray();
    }
}
