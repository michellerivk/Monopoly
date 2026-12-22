using UnityEngine;

[CreateAssetMenu(menuName = "Monopoly/Board Camera Feel", fileName = "Board Camera Feel")]
public sealed class BoardCameraFeelSO : ScriptableObject
{
    [SerializeField] private BoardCameraFeel feel = new();

    public BoardCameraFeel Feel => feel;
}
