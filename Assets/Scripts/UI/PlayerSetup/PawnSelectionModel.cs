using System;
using System.Collections.Generic;

public sealed class PawnSelectionModel
{
    private readonly int optionCount;
    private readonly int[] selectedOptionIndices;

    public PawnSelectionModel(int playerCapacity, int optionCount)
    {
        if (playerCapacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(playerCapacity));
        }

        if (optionCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(optionCount));
        }

        this.optionCount = optionCount;
        selectedOptionIndices = new int[playerCapacity];

        for (int playerIndex = 0; playerIndex < playerCapacity; playerIndex++)
        {
            selectedOptionIndices[playerIndex] = playerIndex % optionCount;
        }
    }

    public int GetSelectedOptionIndex(int playerIndex)
    {
        ValidatePlayerIndex(playerIndex);
        return selectedOptionIndices[playerIndex];
    }

    public int FindOwner(int optionIndex, int activePlayerCount)
    {
        ValidateOptionIndex(optionIndex);
        ValidateActivePlayerCount(activePlayerCount);

        for (int playerIndex = 0; playerIndex < activePlayerCount; playerIndex++)
        {
            if (selectedOptionIndices[playerIndex] == optionIndex)
            {
                return playerIndex;
            }
        }

        return -1;
    }

    public void Select(int playerIndex, int optionIndex, int activePlayerCount)
    {
        ValidatePlayerIndex(playerIndex);
        ValidateOptionIndex(optionIndex);
        ValidateActivePlayerCount(activePlayerCount);

        if (playerIndex >= activePlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }

        int currentOptionIndex = selectedOptionIndices[playerIndex];
        if (currentOptionIndex == optionIndex)
        {
            return;
        }

        int currentOwner = FindOwner(optionIndex, activePlayerCount);
        if (currentOwner >= 0)
        {
            selectedOptionIndices[currentOwner] = currentOptionIndex;
        }

        selectedOptionIndices[playerIndex] = optionIndex;
    }

    public void EnsureUniqueSelections(int activePlayerCount)
    {
        ValidateActivePlayerCount(activePlayerCount);
        if (activePlayerCount > optionCount)
        {
            throw new InvalidOperationException(
                $"{activePlayerCount} active players require at least that many pawn choices.");
        }

        var usedOptions = new HashSet<int>();
        for (int playerIndex = 0; playerIndex < activePlayerCount; playerIndex++)
        {
            int optionIndex = selectedOptionIndices[playerIndex];
            if (optionIndex >= 0 && optionIndex < optionCount && usedOptions.Add(optionIndex))
            {
                continue;
            }

            for (int candidateIndex = 0; candidateIndex < optionCount; candidateIndex++)
            {
                if (!usedOptions.Add(candidateIndex))
                {
                    continue;
                }

                selectedOptionIndices[playerIndex] = candidateIndex;
                break;
            }
        }
    }

    private void ValidatePlayerIndex(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= selectedOptionIndices.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }
    }

    private void ValidateOptionIndex(int optionIndex)
    {
        if (optionIndex < 0 || optionIndex >= optionCount)
        {
            throw new ArgumentOutOfRangeException(nameof(optionIndex));
        }
    }

    private void ValidateActivePlayerCount(int activePlayerCount)
    {
        if (activePlayerCount < 0 || activePlayerCount > selectedOptionIndices.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(activePlayerCount));
        }
    }
}
