public interface IPropertyRentFormattingStrategy
{
    RentCalculation SupportedCalculation { get; }
    string Format(PropertyDefinitionSO property);
}
