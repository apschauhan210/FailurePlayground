namespace OrderApi.Services.Contract;

public interface IPaymentGateway
{
    Task<string> ChargeAsync(long orderId, string idempotencyKey);
}