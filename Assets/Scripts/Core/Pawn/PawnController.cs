using System;
using UnityEngine;

public class PawnController : MonoBehaviour
{
    [SerializeField] private BoardView _boardView;
    [SerializeField] private PawnView _pawnView;

    public int CurrentSpaceIndex { get; private set; }
    private int destinationIndex;
    //public event Action<int> OnMoveSpaces;
    
    public void CalculateSpacesToMove(int spaces)
    {
        destinationIndex = (CurrentSpaceIndex + spaces) % _boardView.SpaceCount;
        //OnMoveSpaces?.Invoke(destinationIndex);     
    }
}
