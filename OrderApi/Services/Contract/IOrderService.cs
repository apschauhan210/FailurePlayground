using OrderApi.Enums;
using OrderApi.Models;

namespace OrderApi.Services.Contract;

public interface IOrderService
{
    Task<Order> CreateOrderAsync(Order order);

    Task<Order> GetOrderByIdAsync(long id);

    Task<Order> ChangeStatusAsync(long id, OrderStatus toStatus, string idempotencyKey);

    Task TestTransaction(long orderId);
}