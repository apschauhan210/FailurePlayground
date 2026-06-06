namespace OrderApi.Services.Contract;

public interface IEmailService {
    Task SendOrderCompletedEmail(long orderId);
}