using UnityEngine;

public class PawnView : MonoBehaviour
{
    [SerializeField] private PawnController _pawnController;

    void OnEnable()
    {
        //_pawnController.OnMoveSpaces += MovePawn;
    }
    void OnDisable()
    {
        //_pawnController.OnMoveSpaces -= MovePawn;
    }

    private void MovePawn(int toIndex)
    {
        
    }
}
