using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.SignalR;
using OrderApi.Enums;

namespace OrderApi.Models;

public class PaymentIdempotencyRequest
{
    [Key]
    public required string IdempotencyKey {get; set;}

    public PaymentStatus PaymentStatus {get; set;}

    public string? Response {get; set;}
}