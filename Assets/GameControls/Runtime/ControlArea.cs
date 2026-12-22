using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameControls
{
    // A window or card. While it is open and on top, a controller can only reach what is inside it.
    [DisallowMultipleComponent]
    public sealed class ControlArea : MonoBehaviour
    {
        [SerializeField] private ControlStateSO state;
        [Tooltip("The first of these that can be used is selected when the area opens.")]
        [SerializeField] private Selectable[] startingPoints;
        [Tooltip("What the Back button of the controller presses. Empty: nothing.")]
        [SerializeField] private Button backButton;
        [Tooltip("Starts at the last choice when the area opens again.")]
        [SerializeField] private bool remembersChoice;

        private Selectable lastChoice;

        // Off while going back would lose something, such as the place in an online room.
        public bool CanGoBack { get; set; } = true;

        private void Awake()
        {
            if (state == null) throw new InvalidOperationException($"{name}'s control area has no control state.");
        }

        private void OnEnable() => state.Open(this);

        private void OnDisable()
        {
            state.Close(this);
            if (!remembersChoice) lastChoice = null;
        }

        internal bool Allows(Selectable control) => control != null && control.isActiveAndEnabled &&
            control.IsInteractable() && control.navigation.mode != Navigation.Mode.None &&
            control.transform.IsChildOf(transform);

        internal void Remember(Selectable control) => lastChoice = control;

        internal Selectable FindStart()
        {
            if (Allows(lastChoice)) return lastChoice;

            Selectable start = startingPoints.FirstOrDefault(Allows);
            return start != null ? start : FindControls().FirstOrDefault();
        }

        internal Selectable FindNeighbour(Selectable from, Vector2 direction)
        {
            Selectable[] others = FindControls().Where(control => control != from).ToArray();
            int found = DirectionSearch.Find(ScreenPlace.Of(from), direction, others.Select(ScreenPlace.Of).ToArray());
            return found == DirectionSearch.Nothing ? null : others[found];
        }

        internal void GoBack(EventSystem events)
        {
            if (!CanGoBack || backButton == null || !backButton.isActiveAndEnabled) return;

            ExecuteEvents.Execute(backButton.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        private Selectable[] FindControls() => GetComponentsInChildren<Selectable>().Where(Allows).ToArray();
    }
}
