public readonly struct PropertyOwnershipTransferCheck
{
    public bool IsAllowed =>
        FailureReason == PropertyOwnershipTransferFailureReason.None;

    public PropertyOwnershipTransferFailureReason FailureReason { get; }

    private PropertyOwnershipTransferCheck(
        PropertyOwnershipTransferFailureReason failureReason)
    {
        FailureReason = failureReason;
    }

    public static PropertyOwnershipTransferCheck Allowed()
    {
        return new PropertyOwnershipTransferCheck(
            PropertyOwnershipTransferFailureReason.None);
    }

    public static PropertyOwnershipTransferCheck Denied(
        PropertyOwnershipTransferFailureReason failureReason)
    {
        return new PropertyOwnershipTransferCheck(failureReason);
    }
}
