using Microsoft.EntityFrameworkCore;
using OrderApi.Models;

namespace OrderApi.Data;

public class AppDbContext: DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options): base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<PaymentIdempotencyRequest> PaymentIdempotencyRequest => Set<PaymentIdempotencyRequest>();
    
    public DbSet<OutboxMessage> OutboxMessage => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>()
            .Property(o => o.Status)
            .HasConversion<string>();

        modelBuilder.Entity<PaymentIdempotencyRequest>()
            .Property(r => r.PaymentStatus)
            .HasConversion<string>();

        modelBuilder.Entity<OutboxMessage>()
            .Property(r => r.EventType)
            .HasConversion<string>();

        base.OnModelCreating(modelBuilder);
    }
}