using CommonLibraries;
using LetsShop.Services.Baskets.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Baskets;

/// <summary>The tables of the baskets.</summary>
public interface IBasketDbContext : IDbContext
{
    DbSet<Basket> Baskets { get; }

    DbSet<BasketItem> BasketItems { get; }
}
