using System;
using System.Linq;
using UnityEngine;

// Shows everyone in the match. Online each player otherwise sees only their own money.
[DisallowMultipleComponent]
public sealed class PlayerOverviewPanel : MonoBehaviour
{
    private const float SecondsBetweenChecks = 0.2f;

    [SerializeField] private LocalGameSession game;
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private PlayerOverviewRow[] rows;

    private PlayerState[] players = Array.Empty<PlayerState>();
    private float nextCheck;

    private void Awake()
    {
        if (game == null || resolver == null || rows == null || rows.Any(row => row == null))
            throw new InvalidOperationException($"{name}'s overview references are incomplete.");
    }

    private void Start()
    {
        if (game.PlayerCount > rows.Length)
            throw new InvalidOperationException($"{name} has {rows.Length} rows for {game.PlayerCount} players.");

        players = game.PawnControllers.Select(pawn => pawn.PlayerState).ToArray();
        IPlayerColorProvider colors = new PawnPlayerColorProvider(game);
        for (int seat = 0; seat < rows.Length; seat++)
        {
            rows[seat].gameObject.SetActive(seat < players.Length);
            if (seat >= players.Length) continue;

            rows[seat].Introduce(players[seat].DisplayName, colors.GetColor(players[seat]), players[seat] == game.LocalPlayer);
            rows[seat].ShowMoney(players[seat].Money);
            players[seat].OnMoneyChanged += RefreshMoney;
        }

        game.TurnStarted += ShowTurn;
        ShowTurn(game.CurrentPlayer);
        ShowStatuses();
    }

    private void OnDestroy()
    {
        if (game != null) game.TurnStarted -= ShowTurn;
        foreach (PlayerState player in players) player.OnMoneyChanged -= RefreshMoney;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheck) return;

        nextCheck = Time.unscaledTime + SecondsBetweenChecks;
        ShowStatuses();
    }

    // Money changes on screen when its move is played, not when the rules decide it.
    private void RefreshMoney()
    {
        int[] money = players.Select(player => player.Money).ToArray();
        bool atOnce = resolver.Presentation.IsJumping;
        resolver.Presentation.Show(() =>
        {
            if (this == null) return;
            for (int seat = 0; seat < money.Length; seat++)
            {
                if (atOnce) rows[seat].ShowMoney(money[seat]);
                else rows[seat].CountMoneyTo(money[seat]);
            }
        });
    }

    private void ShowTurn(PlayerState current)
    {
        for (int seat = 0; seat < players.Length; seat++) rows[seat].ShowTurn(players[seat] == current);
    }

    private void ShowStatuses()
    {
        for (int seat = 0; seat < players.Length; seat++)
            rows[seat].ShowStatus(players[seat].IsBankrupt ? "OUT" : game.Link?.IsAway(seat) == true ? "AWAY" : string.Empty);
    }
}
