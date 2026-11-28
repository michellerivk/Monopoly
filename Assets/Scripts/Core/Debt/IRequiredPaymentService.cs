using System;

public interface IRequiredPaymentService
{
    void Request(PaymentRequest payment, Action<PaymentResult> completed);
    void Request(PaymentRequest payment, PaymentContinuation continuation);
}
