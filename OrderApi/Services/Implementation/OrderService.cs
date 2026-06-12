using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrderApi.Data;
using OrderApi.Enums;
using OrderApi.Exceptions;
using OrderApi.Models;
using OrderApi.Services.Contract;

namespace OrderApi.Services.Implementation;

public class OrderService : IOrderService
{
    private readonly AppDbContext _db;
    private DbSet<Order> orders;
    private IPaymentGateway _paymentGateway;
    private ILogger<OrderService> _logger;

    private static readonly int maxAttempts = 3;

    public OrderService(AppDbContext db, IPaymentGateway paymentGateway, ILogger<OrderService> logger)
    {
        _db = db;
        orders = db.Orders;

        _paymentGateway = paymentGateway;
        _logger = logger;
    }

    public async Task<Order> CreateOrderAsync(Order order)
    {
        orders.Add(order);

        await _db.SaveChangesAsync();

        return order;
    }

    public async Task<Order> GetOrderByIdAsync(long id)
    {
        Order order = await orders.Where(o => o.Id == id).FirstOrDefaultAsync();

        if (order is null)
            throw new OrderNotFoundException($"Order with id: {id} does not exist");

        return order;
    }

    public async Task<Order> ChangeStatusAsync(long id, OrderStatus toStatus, string idempotencyKey)
    {
        Order order = await orders.Where(o => o.Id == id).FirstOrDefaultAsync();

        if (order is null)
            throw new OrderNotFoundException($"Order with id: {id} does not exist");

        bool isValid = ValidateState(order.Status, toStatus);

        if (!isValid)
        {
            throw new InvalidStatusTransitionException($"Cannot change status from {order.Status} to {toStatus}");
        }

        await Task.Delay(10000);

        // CompleteOrder handles all the Completion steps(status change, payment, emitting event and comitting transactions)
        // if (toStatus == OrderStatus.Completed)
        // {
        //     await CompleteOrder(order, idempotencyKey);
        // }
        // else // Just change the status and save in DB
        // {
        //     order.Status = toStatus;
        //     await _db.SaveChangesAsync();
        // }

        order.Status = toStatus;
        order.Version++;
        await _db.SaveChangesAsync();

        return order;
    }

    private bool ValidateState(OrderStatus fromStatus, OrderStatus toStatus)
    {
        bool valid = fromStatus switch
        {
            OrderStatus.Pending => toStatus == OrderStatus.Processing,
            OrderStatus.Processing => toStatus == OrderStatus.Completed || toStatus == OrderStatus.Failed,
            OrderStatus.Completed => false,
            OrderStatus.Failed => false,
            _ => false
        };

        return valid;
    }

    private async Task CompleteOrder(Order order, string idempotencyKey)
    {
        try
        {
            await ChargePaymentAsync(order, idempotencyKey);

            order.Status = OrderStatus.Completed;

            await _db.OutboxMessage.AddAsync(
                new OutboxMessage()
                {
                    EventType = EventType.OrderCompleted,
                    Payload = JsonSerializer.Serialize(
                        new
                        {
                            OrderId = order.Id
                        }
                    ),
                    Processed = false,
                    CreatedOn = DateTime.UtcNow
                }
            );

            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError($"Couldn't complete the order: {order.Id}. Exception ocurred: {ex.Message}", ex);
            throw;
        }
        catch (Exception)
        {
            throw;
        }

    }


    private async Task ChargePaymentAsync(Order order, string idempotencyKey)
    {
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                _logger.LogInformation($"Charging for Order: {order.Id}, attempt: {attempt}");
                await _paymentGateway.ChargeAsync(order.Id, idempotencyKey);
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Payment attempt {attempt} failed for order {order.Id}");
                if (attempt == maxAttempts)
                    throw;
                await Task.Delay(1000);
            }
        }
    }
}