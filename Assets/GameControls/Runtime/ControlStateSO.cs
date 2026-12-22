using System;
using UnityEngine;

namespace GameControls
{
    // Which windows are open, and whether the player uses a controller. Windows and scenes share this one asset, so
    // they need no reference to each other. Nothing in it is saved.
    [CreateAssetMenu(fileName = "Control State", menuName = "Game Controls/Control State")]
    public sealed class ControlStateSO : ScriptableObject
    {
        [NonSerialized] private readonly AreaStack<ControlArea> areas = new AreaStack<ControlArea>();
        [NonSerialized] private bool usesController;

        public event Action ModeChanged;

        // True as well while the arrow keys are used.
        public bool UsesController
        {
            get => usesController;
            internal set
            {
                if (usesController == value) return;

                usesController = value;
                ModeChanged?.Invoke();
            }
        }

        public ControlArea TopArea => areas.Top;

        internal void Open(ControlArea area) => areas.Open(area);

        internal void Close(ControlArea area) => areas.Close(area);
    }
}
