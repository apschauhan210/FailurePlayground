using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderApi.Data;
using OrderApi.Enums;
using OrderApi.Models;
using OrderApi.Services.Contract;

namespace OrderApi.Controllers;

[ApiController]
[Route("order")]
public class OrderController: ControllerBase
{
    private IOrderService _orderService;
    private readonly ILogger<OrderController> _logger;

    public OrderController(IOrderService orderService, ILogger<OrderController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(Order order)
    {
        Order res = await _orderService.CreateOrderAsync(order);

        return CreatedAtAction(nameof(GetOrderById), new {id = res.Id}, res);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetOrderById(long id)
    {
        Order order = await _orderService.GetOrderByIdAsync(id);

        return Ok(order);
    }

    [HttpPatch("{id:long}")]
    public async Task<IActionResult> ChangeStatus(long id, OrderStatus status, [FromHeader(Name = "Idempotency-Key")]string? idempotencyKey)
    {
        if(status == OrderStatus.Completed && string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new ValidationException("Idempotency-Key header is required when completing an order");
        }
        
        return Ok(await _orderService.ChangeStatusAsync(id, status, idempotencyKey));
    }

    [HttpPatch("transaction/{orderId:long}")]
    public async Task<IActionResult> TestTransaction(long orderId)
    {
        try
        {
            await _orderService.TestTransaction(orderId);
            return Ok();
        }
        catch
        {
            throw;
        }
    }
}