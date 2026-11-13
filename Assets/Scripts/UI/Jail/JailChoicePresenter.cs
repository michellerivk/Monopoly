using System;

public sealed class JailChoicePresenter
{
    public JailChoiceModel Present(PlayerState player, bool canPay, bool canRoll, bool canUseCard)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        int attemptsRemaining = Math.Max(0, JailChoiceService.MaximumJailTurns - player.JailTurnCount);
        string attemptWord = attemptsRemaining == 1 ? "attempt" : "attempts";
        return new JailChoiceModel(
            player.DisplayName,
            $"Cash: ${player.Money:N0}    |    Jail cards: {player.GetOutOfJailCardCount}",
            $"{attemptsRemaining} doubles {attemptWord} remaining before the ${JailChoiceService.Fine} fine.",
            canPay ? $"Pay ${JailChoiceService.Fine}" : $"Pay ${JailChoiceService.Fine} (not enough cash)",
            canUseCard ? "Use Card" : "Use Card (none available)",
            canPay,
            canRoll,
            canUseCard);
    }
}
