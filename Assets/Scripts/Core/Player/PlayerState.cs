using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class PlayerState
{
    private readonly List<PropertyDefinitionSO> ownedProperties = new();
    private readonly ReadOnlyCollection<PropertyDefinitionSO> ownedPropertiesView;

    public int PlayerId { get; }
    public string DisplayName { get; }
    public int Money { get; private set; }
    public int CurrentSpaceIndex { get; private set; }
    public bool IsInJail { get; private set; }
    public int JailTurnCount { get; private set; }
    public int GetOutOfJailCardCount { get; private set; }
    public bool IsBankrupt { get; private set; }
    public PlayerMatchStatistics MatchStatistics { get; } = new();
    public IReadOnlyList<PropertyDefinitionSO> OwnedProperties => ownedPropertiesView;

    public event Action OnMoneyChanged;
    public event Action OnJailCardsChanged;
    internal event Action BalanceChangedForRules;
    internal IMatchNotifications Notifications { get; set; }

    internal void SetMoneyWithoutNotification(int balance)
    {
        if (balance < 0) throw new ArgumentOutOfRangeException(nameof(balance));
        Money = balance;
    }

    internal void NotifyMoneyChanged()
    {
        BalanceChangedForRules?.Invoke();
        Notifications.Notify(OnMoneyChanged);
    }

    internal void AnnounceRestored()
    {
        Notifications.Notify(OnMoneyChanged);
        Notifications.Notify(OnJailCardsChanged);
    }

    internal void Restore(PlayerSnapshot snapshot, int spaceIndex, int heldCards)
    {
        ownedProperties.Clear();
        Money = snapshot.Money;
        CurrentSpaceIndex = spaceIndex;
        IsInJail = snapshot.IsInJail;
        JailTurnCount = snapshot.JailTurns;
        GetOutOfJailCardCount = heldCards;
        IsBankrupt = snapshot.IsBankrupt;
        MatchStatistics.RestoreRentCollected(snapshot.RentCollected);
    }

    public PlayerState(int playerId, string displayName, int startingMoney, int startingSpaceIndex = 0)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(playerId), playerId, "Player ID cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("A player must have a display name.", nameof(displayName));
        }

        if (startingMoney < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startingMoney), startingMoney, "Starting money cannot be negative.");
        }

        if (startingSpaceIndex < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startingSpaceIndex), startingSpaceIndex, "Starting space cannot be negative.");
        }

        PlayerId = playerId;
        DisplayName = displayName;
        Money = startingMoney;
        CurrentSpaceIndex = startingSpaceIndex;
        ownedPropertiesView = ownedProperties.AsReadOnly();
    }

    public void AddMoney(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount cannot be negative.");
        }

        Money = checked(Money + amount);

        NotifyMoneyChanged();
    }

    public bool TrySpendMoney(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount cannot be negative.");
        }

        if (amount > Money)
        {
            return false;
        }

        Money -= amount;

        NotifyMoneyChanged();
        return true;
    }

    public void MoveToSpace(int index)
    {
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Space index cannot be negative.");
        }

        CurrentSpaceIndex = index;
    }

    public void EnterJail()
    {
        IsInJail = true;
        JailTurnCount = 0;
    }

    public void RecordJailTurn()
    {
        if (!IsInJail)
        {
            throw new InvalidOperationException("A jail turn cannot be recorded while the player is not in jail.");
        }

        JailTurnCount++;
    }

    public void LeaveJail()
    {
        IsInJail = false;
        JailTurnCount = 0;
    }

    public void ReceiveGetOutOfJailCard()
    {
        // checked makes C# throw an OverflowException instead of silently producing corrupted data
        GetOutOfJailCardCount = checked(GetOutOfJailCardCount + 1);
        Notifications.Notify(OnJailCardsChanged);
    }

    public bool TryUseGetOutOfJailCard()
    {
        if (GetOutOfJailCardCount <= 0)
        {
            return false;
        }

        GetOutOfJailCardCount--;
        Notifications.Notify(OnJailCardsChanged);
        return true;
    }

    public void DeclareBankrupt()
    {
        IsBankrupt = true;
    }

    public void AddProperty(PropertyDefinitionSO property)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (ownedProperties.Contains(property))
        {
            throw new InvalidOperationException($"{DisplayName} already owns {property.name}.");
        }

        ownedProperties.Add(property);
    }

    public bool RemoveProperty(PropertyDefinitionSO property)
    {
        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        return ownedProperties.Remove(property);
    }
}
