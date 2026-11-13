using System;

public interface IRequiredPaymentService
{
    void Request(PaymentRequest payment, Action<PaymentResult> completed);
}
