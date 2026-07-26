using OrderApi.Enums;
using OrderApi.Exceptions;
using OrderApi.Services.Contract;

namespace OrderApi.Services.Implementation;

public class CircuitBreaker : ICircuitBreaker
{
    private ILogger<CircuitBreaker> _logger;
    private readonly object _lock = new();

    private CircuitBreakerState _state { get; set; } = CircuitBreakerState.Closed;

    private int _consecutiveFailures;

    private DateTime _opendAt;

    private readonly int _failureTreshold = 5;

    private readonly TimeSpan _openDuration = TimeSpan.FromSeconds(30);

    private readonly int _maxAttempts = 3;

    public CircuitBreaker(ILogger<CircuitBreaker> logger)
    {
        _logger = logger;
    }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        lock (_lock)
        {
            switch (_state)
            {
                case CircuitBreakerState.Closed:
                    break;

                case CircuitBreakerState.Open:
                    if (DateTime.UtcNow - _opendAt > _openDuration)
                    {
                        _state = CircuitBreakerState.HalfOpen;
                        _logger.LogInformation("Circuit transitioned Open -> HalfOpen");
                    }
                    else
                    {
                        throw new CircuitBreakerOpenException();
                    }

                    break;

                case CircuitBreakerState.HalfOpen: throw new CircuitBreakerOpenException();
            }
        }

        try
        {
            T? res = default;
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                try
                {
                    _logger.LogInformation($"Payment attempt: {attempt}");
                    res = await operation();
                    break;
                }
                catch
                {
                    if (attempt == _maxAttempts)
                        throw;

                    await Task.Delay(1000);
                }
            }

            lock (_lock)
            {
                _state = CircuitBreakerState.Closed;
                _consecutiveFailures = 0;
            }

            return res;
        }
        catch
        {
            lock (_lock)
            {
                if (_state == CircuitBreakerState.HalfOpen)
                {
                    _state = CircuitBreakerState.Open;
                    _opendAt = DateTime.UtcNow;
                    _logger.LogWarning("Circuit transitioned Closed -> Open");

                    throw;
                }

                _consecutiveFailures++;

                if (_consecutiveFailures >= _failureTreshold)
                {
                    _state = CircuitBreakerState.Open;
                    _opendAt = DateTime.UtcNow;
                    _logger.LogWarning("Circuit transitioned Closed -> Open");
                }

                throw;
            }
        }
    }

    public async Task ExecuteAsync(Func<Task> operation)
    {
        await ExecuteAsync<object?>(
            async () =>
            {
                await operation();
                return null;
            });

    }

}