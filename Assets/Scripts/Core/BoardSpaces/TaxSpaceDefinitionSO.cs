using UnityEngine;

[CreateAssetMenu(fileName = "Tax Space", menuName = "Board/Board Space/Tax")]
public sealed class TaxSpaceDefinitionSO : BoardSpaceSO
{
    [SerializeField, Min(0)] private int taxAmount;

    public int TaxAmount => taxAmount;
    public override int? PrintedAmount => taxAmount;
}