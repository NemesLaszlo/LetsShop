using CommonLibraries;
using LetsShop.Services.Orders.Models.Addresses;
using LetsShop.Services.Orders.Models.Counters;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Refunds;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders;

/// <summary>The tables of the orders and of what they need.</summary>
public interface IOrdersDbContext : IDbContext
{
    DbSet<Address> Addresses { get; }

    DbSet<DeliveryMethod> DeliveryMethods { get; }

    DbSet<Order> Orders { get; }

    DbSet<OrderItem> OrderItems { get; }

    DbSet<OrderEvent> OrderEvents { get; }

    DbSet<Refund> Refunds { get; }

    DbSet<Counter> Counters { get; }
}
