using System.Collections.Generic;

public sealed class PropertyFinanceModel
{
    public string Heading { get; set; }
    public string Summary { get; set; }
    public string Property { get; set; }
    public string Status { get; set; }
    public bool IsDebt { get; set; }
    public Dictionary<FinanceAction, bool> Enabled { get; } = new();
}
