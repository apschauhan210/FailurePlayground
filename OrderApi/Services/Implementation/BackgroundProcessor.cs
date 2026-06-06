using OrderApi.Services.Contract;

namespace OrderApi.Services.Implementation;

public class BackgroundProcessor : BackgroundService
{
    private readonly IOutboxProcessor _outboxProcessor;
    private readonly IServiceScopeFactory _scopeFactory;

    public BackgroundProcessor(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();
            var outboxProcessor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
            await outboxProcessor.ProcessAsync(stoppingToken);

            // will need it here also, as BG processor will keep on creating different instances of 
            // the scope along with the services
            await Task.Delay(
                TimeSpan.FromSeconds(5),
                stoppingToken
            );
        }
    }
}