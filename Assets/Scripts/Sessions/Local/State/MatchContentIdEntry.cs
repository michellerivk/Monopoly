using System;
using UnityEngine;

[Serializable]
public sealed class MatchContentIdEntry
{
    [SerializeField] private string id;
    [SerializeField] private ScriptableObject asset;

    public string Id => id;
    public ScriptableObject Asset => asset;
}
