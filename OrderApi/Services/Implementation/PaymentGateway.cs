using OrderApi.Data;
using OrderApi.Exceptions;
using OrderApi.Services.Contract;
using OrderApi.Models;
using OrderApi.Enums;
using Microsoft.EntityFrameworkCore;

namespace OrderApi.Services.Implementation;

public class PaymentGateway : IPaymentGateway
{
    private readonly ILogger<PaymentGateway> _logger;
    private readonly AppDbContext _dbContext;

    public PaymentGateway(ILogger<PaymentGateway> logger, AppDbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
    }

    public async Task<string> ChargeAsync(long orderId, string idempotencyKey)
    {
        // Real paymnet gateways(like Stripe), usually try to insert the request. 
        // 1. If it succeeds, then that flow owns the request, and makes the payment
        // 2. If it fails then:
        //      a. If status if InProgress, it returns with same
        //      b. If status if Failed, it retries 
        //      c. If status is Completed, it returns the same
        // 
        // In our case, we are having issues in our retries, as both the system(payment requester, and payment gateway) lie
        // in the same application. When fetching the entries, dbContext is considering the old requests. 
        // But in realtime application, we have seperate requests for retries, so seperate DB context, thus no issue with that.
        PaymentIdempotencyRequest existing = await _dbContext.PaymentIdempotencyRequest.FirstOrDefaultAsync(r => r.IdempotencyKey == idempotencyKey);
        if (existing is not null)
        {
            if (existing.PaymentStatus == PaymentStatus.Completed)
            {
                return existing.Response;
            }
            else if (existing.PaymentStatus == PaymentStatus.Failed)
            {
                existing.PaymentStatus = PaymentStatus.InProgress;
                await _dbContext.SaveChangesAsync();
                return await ProcessPaymentAsync(orderId, existing);
            }
            else if (existing.PaymentStatus == PaymentStatus.InProgress)
            {
                throw new InvalidOperationException($"Payment for Idempotency-Key: {idempotencyKey}, is already in progress");
            }
            throw new InvalidOperationException($"Unknown payment status: {existing.PaymentStatus}");
        }
        else
        {
            PaymentIdempotencyRequest request = new PaymentIdempotencyRequest()
            {
                IdempotencyKey = idempotencyKey,
                PaymentStatus = PaymentStatus.InProgress,
            };
            await _dbContext.PaymentIdempotencyRequest.AddAsync(request);
            await _dbContext.SaveChangesAsync();
            return await ProcessPaymentAsync(orderId, request);
        }

    }

    private async Task<string> ProcessPaymentAsync(long orderId, PaymentIdempotencyRequest request)
    {
        try
        {
            await Task.Delay(2000);

            if (Random.Shared.Next(1, 4) == 3)
            {
                throw new PaymentGatewayException("Payment gateway timeout");
            }

            string successMessage = $"Payment for {orderId} was successfull.";
            request.Response = successMessage;
            request.PaymentStatus = PaymentStatus.Completed;

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation(successMessage);
            return successMessage;
        }
        catch (Exception)
        {
            try
            {
                request.PaymentStatus = PaymentStatus.Failed;
                await _dbContext.SaveChangesAsync();
            }
            catch
            {
                _logger.LogError($"Unable to process payment for order: {orderId}, with Idempotency-Key: {request.IdempotencyKey}");
            }

            throw;
        }

    }
}