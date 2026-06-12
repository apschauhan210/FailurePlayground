using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using OrderApi.Data;
using OrderApi.Models;
using OrderApi.Services.Contract;

namespace OrderApi.Services.Implementation;

public class OutboxProcessor: IOutboxProcessor
{
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly AppDbContext _db;

    private readonly IEmailService _emailService;

    public OutboxProcessor(AppDbContext dbContext, ILogger<OutboxProcessor> logger, IEmailService emailService)
    {
        _db = dbContext;
        _logger = logger;
        _emailService = emailService;
    }

    public async Task ProcessAsync(CancellationToken cancellationToken)
    {

        var messages = await _db.OutboxMessage
                                .Where(m => !m.Processed)
                                .OrderBy(m => m.Id)
                                .Take(5)
                                .ToListAsync();

        List<OutboxMessage> notProcessed = new();

        foreach (var message in messages)
        {
            var payload = JsonSerializer.Deserialize<JsonObject>(message.Payload);
            bool parsed = long.TryParse(payload["OrderId"]?.ToString(), out long id);
            try
            {
                if (parsed)
                {
                    await _emailService.SendOrderCompletedEmail(id);
                    _logger.LogInformation($"Email sent for the Message: {message.Id}, eventType: {message.EventType}, order: {id}");

                    message.Processed = true;
                }
            }
            catch (Exception)
            {
                notProcessed.Add(message);
                _logger.LogError($"Could not send mail for Message: {message.Id}, eventType: {message.EventType}, order: {id}");
            }
        }

        await _db.SaveChangesAsync();

        // await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
    }
}