using OrderApi.Services.Contract;

namespace OrderApi.Services.Implementation;

public class EmailService : IEmailService
{
    public async Task SendOrderCompletedEmail(long orderId)
    {
        await Task.Delay(1000);

        if(Random.Shared.Next(1, 4) == 3)
        {
            throw new Exception("Email Provider Timeout");
        }
    }
}