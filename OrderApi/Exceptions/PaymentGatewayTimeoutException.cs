namespace OrderApi.Exceptions;

public class PaymentGatewayTimeoutException(string message): PaymentGatewayException(message)
{

}