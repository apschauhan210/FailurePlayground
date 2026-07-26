namespace OrderApi.Exceptions;

public class CircuitBreakerOpenException: Exception
{
    public CircuitBreakerOpenException(): base("Payment service is temporarily unavailable.")
    {
    }
}