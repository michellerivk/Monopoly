using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameControls
{
    // Which windows are open, and whether the player uses a controller. Windows and scenes share this one asset, so
    // they need no reference to each other. Nothing in it is saved.
    [CreateAssetMenu(fileName = "Control State", menuName = "Game Controls/Control State")]
    public sealed class ControlStateSO : ScriptableObject
    {
        [NonSerialized] private readonly AreaStack<ControlArea> areas = new AreaStack<ControlArea>();
        [NonSerialized] private readonly List<ITextKeys> textKeys = new List<ITextKeys>();
        [NonSerialized] private bool usesController;
        [NonSerialized] private InputDevice controller;

        public event Action ModeChanged;

        // True as well while the arrow keys are used.
        public bool UsesController => usesController;

        // The one that was used last. None while the player uses the mouse or the arrow keys.
        public InputDevice Controller => controller;

        public ControlArea TopArea => areas.Top;

        internal void Use(bool selection, InputDevice device)
        {
            if (usesController == selection && controller == device) return;

            usesController = selection;
            controller = device;
            ModeChanged?.Invoke();
        }

        // Whether the window on top lies over this part of the screen.
        internal bool IsCovered(Component part) => TopArea != null && !part.transform.IsChildOf(TopArea.transform) &&
            TopArea.Layer >= CanvasLayer.Of(part);

        internal void Open(ControlArea area, int layer) => areas.Open(area, layer);

        internal void Close(ControlArea area) => areas.Close(area);

        internal void Add(ITextKeys keys) => textKeys.Add(keys);

        internal void Remove(ITextKeys keys) => textKeys.Remove(keys);

        internal ITextKeys FindKeys(TMP_InputField field) => textKeys.Find(keys => keys.Fits(field));
    }
}
