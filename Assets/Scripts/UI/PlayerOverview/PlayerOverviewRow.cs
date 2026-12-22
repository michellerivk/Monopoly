using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One player in the overview: color, name, money, whose turn it is, and whether they are away or out.
[DisallowMultipleComponent]
public sealed class PlayerOverviewRow : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private GameObject turnMarker;
    [SerializeField] private Image pawn;
    [SerializeField] private TMP_Text playerName;
    [SerializeField] private TMP_Text status;
    [SerializeField] private MoneyLabel money;
    [Tooltip("How visible a player is who is away or out of the match.")]
    [SerializeField, Range(0.1f, 1f)] private float missingAlpha = 0.7f;

    private void Awake()
    {
        if (group == null || turnMarker == null || pawn == null || playerName == null || status == null || money == null)
            throw new InvalidOperationException($"{name}'s player references are incomplete.");
    }

    public void Introduce(string displayName, Color color, bool isLocalPlayer)
    {
        pawn.color = color;
        playerName.text = displayName;
        playerName.fontStyle = isLocalPlayer ? FontStyles.Bold : FontStyles.Normal;
    }

    public void ShowMoney(int amount) => money.Show(amount);

    public void CountMoneyTo(int amount) => money.CountTo(amount);

    public void ShowTurn(bool isTheirTurn) => turnMarker.SetActive(isTheirTurn);

    // An empty text means that the player simply plays.
    public void ShowStatus(string text)
    {
        status.text = text;
        group.alpha = text.Length == 0 ? 1f : missingAlpha;
    }
}
