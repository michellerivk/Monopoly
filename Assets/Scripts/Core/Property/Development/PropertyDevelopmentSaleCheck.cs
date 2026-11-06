public readonly struct PropertyDevelopmentSaleCheck
{
    public bool IsAllowed =>
        FailureReason == PropertyDevelopmentSaleFailureReason.None;

    public PropertyDevelopmentSaleFailureReason FailureReason { get; }

    private PropertyDevelopmentSaleCheck(
        PropertyDevelopmentSaleFailureReason failureReason)
    {
        FailureReason = failureReason;
    }

    public static PropertyDevelopmentSaleCheck Allowed()
    {
        return new PropertyDevelopmentSaleCheck(
            PropertyDevelopmentSaleFailureReason.None);
    }

    public static PropertyDevelopmentSaleCheck Denied(
        PropertyDevelopmentSaleFailureReason failureReason)
    {
        return new PropertyDevelopmentSaleCheck(failureReason);
    }
}
