using System;
using UnityEditor;

namespace Monopoly.Tests
{
    internal static class GameplayTestPlayers
    {
        public static void Arrange(LocalGameSession session, int cash = 1500, int spaceIndex = 0)
        {
            foreach (PawnController pawn in session.PawnControllers)
            {
                SetCash(pawn.PlayerState, cash);
                pawn.PlayerState.MoveToSpace(spaceIndex);
            }
        }

        public static void SetCash(PlayerState player, int amount)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));

            int difference = amount - player.Money;
            if (difference > 0) player.AddMoney(difference);
            else if (difference < 0) player.TrySpendMoney(-difference);
        }

        public static int ConfiguredStartingCash(PlayerRuntime runtime) => ReadSetting(runtime, "startingMoney");

        public static int ConfiguredStartingSpace(PlayerRuntime runtime) => ReadSetting(runtime, "startingSpaceIndex");

        private static int ReadSetting(PlayerRuntime runtime, string propertyName)
        {
            using SerializedObject serialized = new(runtime);
            return serialized.FindProperty(propertyName).intValue;
        }
    }
}
