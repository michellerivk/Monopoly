internal readonly struct PropertyLandingAction
{
    public PropertyLandingAction(bool needsAcquisition, PaymentRequest payment)
    {
        NeedsAcquisition = needsAcquisition;
        Payment = payment;
    }

    public bool NeedsAcquisition { get; }
    public PaymentRequest Payment { get; }
}
