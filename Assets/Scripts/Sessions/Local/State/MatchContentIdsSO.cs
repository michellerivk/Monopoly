using System.Collections.Generic;
using UnityEngine;

public sealed class MatchContentIdsSO : ScriptableObject
{
    [SerializeField] private string version;
    [SerializeField] private List<MatchContentIdEntry> entries;

    public string Version => version;
    public IReadOnlyList<MatchContentIdEntry> Entries => entries;
}
