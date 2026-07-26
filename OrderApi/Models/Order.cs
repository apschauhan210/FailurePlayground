using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OrderApi.Enums;

namespace OrderApi.Models;

public class Order
{
    public long Id { get; set; }

    [Required]
    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Timestamp]
    [Column("xmin")]
    public uint Version {get; private set;}
}