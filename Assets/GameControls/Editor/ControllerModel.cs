using UnityEngine.InputSystem;

namespace GameControls.Editor
{
    // A kind of controller that the one on the screen can pretend to be. The names are written on the buttons.
    internal sealed class ControllerModel
    {
        // The real layout only understands messages from the real controller, so this one copies its names and habits.
        private const string NintendoLayout = @"{
            ""name"": ""OnScreenNintendoController"",
            ""extend"": ""Gamepad"",
            ""controls"": [
                { ""name"": ""buttonSouth"", ""displayName"": ""B"", ""usages"": [""Back"", ""Cancel""] },
                { ""name"": ""buttonEast"", ""displayName"": ""A"", ""usages"": [""PrimaryAction"", ""Submit""] },
                { ""name"": ""buttonWest"", ""displayName"": ""Y"" },
                { ""name"": ""buttonNorth"", ""displayName"": ""X"" },
                { ""name"": ""start"", ""displayName"": ""Plus"" }
            ]
        }";

        public static readonly ControllerModel[] All =
        {
            new ControllerModel("Xbox", "Gamepad", "A", "B", "X", "Y", "\u2261", selectsWithSouth: true),
            new ControllerModel("PlayStation", "DualShockGamepad", "\u2715", "\u25CB", "\u25A1", "\u25B3", "\u2261", selectsWithSouth: true),
            new ControllerModel("Nintendo", "OnScreenNintendoController", "B", "A", "Y", "X", "+", selectsWithSouth: false)
        };

        private ControllerModel(string name, string layout, string south, string east, string west, string north, string start,
            bool selectsWithSouth)
        {
            Name = name;
            Layout = layout;
            South = south;
            East = east;
            West = west;
            North = north;
            Start = start;
            SelectsWithSouth = selectsWithSouth;
        }

        public string Name { get; }
        public string Layout { get; }
        public string South { get; }
        public string East { get; }
        public string West { get; }
        public string North { get; }
        public string Start { get; }

        // Nintendo selects with the button on the right and goes back with the one at the bottom.
        public bool SelectsWithSouth { get; }

        public VirtualController Connect()
        {
            if (!SelectsWithSouth) InputSystem.RegisterLayout(NintendoLayout);
            return new VirtualController(Layout);
        }
    }
}
