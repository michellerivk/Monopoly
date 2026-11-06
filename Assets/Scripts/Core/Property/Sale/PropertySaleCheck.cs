public readonly struct PropertySaleCheck
{
    public bool IsAllowed => FailureReason == PropertySaleFailureReason.None;

    public PropertySaleFailureReason FailureReason { get; }
    public PropertyOwnershipTransferFailureReason TransferFailureReason { get; }

    private PropertySaleCheck(
        PropertySaleFailureReason failureReason,
        PropertyOwnershipTransferFailureReason transferFailureReason)
    {
        FailureReason = failureReason;
        TransferFailureReason = transferFailureReason;
    }

    public static PropertySaleCheck Allowed()
    {
        return new PropertySaleCheck(
            PropertySaleFailureReason.None,
            PropertyOwnershipTransferFailureReason.None);
    }

    public static PropertySaleCheck Denied(
        PropertySaleFailureReason failureReason,
        PropertyOwnershipTransferFailureReason transferFailureReason =
            PropertyOwnershipTransferFailureReason.None)
    {
        return new PropertySaleCheck(failureReason, transferFailureReason);
    }
}
