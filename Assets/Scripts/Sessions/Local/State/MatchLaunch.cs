using System;

// How the Gameplay scene opens: which match it shows, who plays, and what this computer does with it.
public sealed class MatchLaunch
{
    private MatchLaunch(Guid matchId) => MatchId = matchId;

    public Guid MatchId { get; }
    public MatchSnapshot Snapshot { get; private set; }
    public string Notice { get; private set; }
    public bool Autosave { get; private set; }

    // Empty for a local game, which reads the players from the setup screen.
    public PlayerSetupData Players { get; private set; }
    public IMatchLink Link { get; private set; }

    // A guest never deals cards or starts a turn. The host's state decides everything.
    public bool WaitsForState => Link?.IsHost == false;

    public static MatchLaunch Local(MatchSnapshot snapshot = null, string notice = null, bool autosave = false) =>
        new(snapshot?.MatchId ?? Guid.NewGuid()) { Snapshot = snapshot, Notice = notice, Autosave = autosave };

    public static MatchLaunch Online(Guid matchId, PlayerSetupData players, IMatchLink link) => new(matchId)
    {
        Players = players ?? throw new ArgumentNullException(nameof(players)),
        Link = link ?? throw new ArgumentNullException(nameof(link))
    };
}
