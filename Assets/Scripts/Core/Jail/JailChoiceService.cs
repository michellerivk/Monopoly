using System;

public sealed class JailChoiceService
{
    public const int Fine = 50;
    public const int MaximumJailTurns = 3;

    private readonly IJailCardUser jailCards;

    public JailChoiceService(IJailCardUser jailCards)
    {
        this.jailCards = jailCards ?? throw new ArgumentNullException(nameof(jailCards));
    }

    public bool CanChoose(PlayerState player)
    {
        return player != null && player.IsInJail && !player.IsBankrupt;
    }

    public bool CanPay(PlayerState player)
    {
        return CanChoose(player) && player.Money >= Fine;
    }

    public bool CanUseCard(PlayerState player)
    {
        return CanChoose(player) && player.GetOutOfJailCardCount > 0;
    }

    public bool TryPay(PlayerState player)
    {
        if (!CanPay(player) || !player.TrySpendMoney(Fine))
        {
            return false;
        }

        player.LeaveJail();
        return true;
    }

    public bool TryUseCard(PlayerState player)
    {
        if (!CanUseCard(player) || !jailCards.TryUseGetOutOfJailCard(player))
        {
            return false;
        }

        player.LeaveJail();
        return true;
    }
}
