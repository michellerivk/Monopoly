public readonly struct PropertyDevelopmentCheck
{
    public bool IsAllowed => FailureReason == PropertyDevelopmentFailureReason.None;
    public PropertyDevelopmentFailureReason FailureReason { get; }

    private PropertyDevelopmentCheck(PropertyDevelopmentFailureReason failureReason)
    {
        FailureReason = failureReason;
    }

    public static PropertyDevelopmentCheck Allowed()
    {
        return new PropertyDevelopmentCheck(PropertyDevelopmentFailureReason.None);
    }

    public static PropertyDevelopmentCheck Denied( PropertyDevelopmentFailureReason failureReason)
    {
        return new PropertyDevelopmentCheck(failureReason);
    }
}
