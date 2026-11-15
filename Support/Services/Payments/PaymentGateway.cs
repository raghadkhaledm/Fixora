namespace Fixora.Support.Services.Payments;

public interface PaymentGateway
{
    GatewayResult Charge(double amount, CardInfo card, string reference);

    GatewayResult Refund(string transactionRef, double amount);
}
