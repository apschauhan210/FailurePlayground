namespace OrderApi.Services.Contract;

public interface IOutboxProcessor
{
    Task ProcessAsync(CancellationToken stoppingToken);
}