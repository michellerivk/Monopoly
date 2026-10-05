using System;
using UnityEngine;

public class BoardSpaceResolver : MonoBehaviour
{
    public event Action<PawnController, BoardSpaceType> PickedUpCard;
    public event Action<BoardSpaceSO> HandleBoardSpaceResolved;

    private BoardSpaceSO currentLandedSpace;
    private bool isResolving;

    public void ResolveBoardSpace(PawnController pawnController, BoardSpaceSO landedSpace)
    {
        if (pawnController == null)
        {
            throw new ArgumentNullException(nameof(pawnController));
        }

        if (landedSpace == null)
        {
            throw new ArgumentNullException(nameof(landedSpace));
        }

        if (isResolving)
        {
            throw new InvalidOperationException("A board space is already being resolved.");
        }

        PlayerState state = pawnController.PlayerState;
        currentLandedSpace = landedSpace;
        isResolving = true;

        switch (landedSpace.SpaceType)
        {
            case BoardSpaceType.Go:
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Chance:
                ResolveCardSpace(pawnController, BoardSpaceType.Chance);
                break;

            case BoardSpaceType.CommunityChest:
                ResolveCardSpace(pawnController, BoardSpaceType.CommunityChest);
                break;

            case BoardSpaceType.FreeParking:
            //TODO: Add something more interesting
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Utility:
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Railroad:
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Property:
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Jail:
            // TODO: Add something more interesting
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Tax:
                if (!state.TrySpendMoney(200))
                {
                    state.DeclareBankrupt();
                }

                AnnounceBoardResolved();
                break;

            case BoardSpaceType.GoToJail:
                pawnController.MoveDirectlyToSpace(BoardSpaceType.Jail, () =>
                {
                    state.EnterJail();
                    AnnounceBoardResolved();
                });
                break;

            default:
                currentLandedSpace = null;
                isResolving = false;
                throw new ArgumentOutOfRangeException(
                    nameof(landedSpace), landedSpace.SpaceType, "Unsupported board-space type.");
        }
    }

    public void CompleteCardResolution()
    {
        if (!isResolving || currentLandedSpace == null ||
            (currentLandedSpace.SpaceType != BoardSpaceType.Chance &&
             currentLandedSpace.SpaceType != BoardSpaceType.CommunityChest))
        {
            throw new InvalidOperationException("There is no card space waiting to be resolved.");
        }

        AnnounceBoardResolved();
    }

    private void ResolveCardSpace(PawnController pawnController, BoardSpaceType spaceType)
    {
        Action<PawnController, BoardSpaceType> handlers = PickedUpCard;
        if (handlers == null)
        {
            AnnounceBoardResolved();
            return;
        }

        handlers.Invoke(pawnController, spaceType);
    }

    private void AnnounceBoardResolved()
    {
        BoardSpaceSO resolvedSpace = currentLandedSpace;
        currentLandedSpace = null;
        isResolving = false;
        HandleBoardSpaceResolved?.Invoke(resolvedSpace);
    }
}
