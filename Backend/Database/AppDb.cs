using System.Text.RegularExpressions;
using CommonLibraries;
using LetsShop.Services.App;
using LetsShop.Services.App.Models.Jobs;
using LetsShop.Services.Baskets;
using LetsShop.Services.Baskets.Models;
using LetsShop.Services.Catalog;
using LetsShop.Services.Catalog.Models.Names;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Email;
using LetsShop.Services.Email.Models;
using LetsShop.Services.Orders;
using LetsShop.Services.Orders.Models.Addresses;
using LetsShop.Services.Orders.Models.Counters;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Refunds;
using LetsShop.Services.Payments;
using LetsShop.Services.Payments.Models.Disputes;
using LetsShop.Services.Payments.Models.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace LetsShop.Database;

/// <summary>
/// The tables of the application. Each service brings its own and an interface for them. The class for each engine below only
/// separates the migrations.
/// </summary>
public abstract partial class AppDb(DbContextOptions options) : AppDbContext(options), IJobRunDbContext, IEmailDbContext, ICatalogDbContext,
    IBasketDbContext, IOrdersDbContext, IPaymentsDbContext
{
    public DbSet<JobRun> JobRuns => Set<JobRun>();

    public DbSet<OutboxEmail> OutboxEmails => Set<OutboxEmail>();

    public DbSet<Brand> Brands => Set<Brand>();

    public DbSet<ProductType> ProductTypes => Set<ProductType>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductPicture> ProductPictures => Set<ProductPicture>();

    public DbSet<PictureCleanUp> PictureCleanUps => Set<PictureCleanUp>();

    public DbSet<Basket> Baskets => Set<Basket>();

    public DbSet<BasketItem> BasketItems => Set<BasketItem>();

    public DbSet<Address> Addresses => Set<Address>();

    public DbSet<DeliveryMethod> DeliveryMethods => Set<DeliveryMethod>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<OrderEvent> OrderEvents => Set<OrderEvent>();

    public DbSet<Refund> Refunds => Set<Refund>();

    public DbSet<Counter> Counters => Set<Counter>();

    public DbSet<Dispute> Disputes => Set<Dispute>();

    public DbSet<StripeEvent> StripeEvents => Set<StripeEvent>();

    /// <summary>
    /// The collation that compares texts character by character. With the usual ones, some engines find "cafe" in "Café", and a space or a
    /// hyphen in a name moves it to another place on each engine. Null when the engine compares like this anyway.
    /// </summary>
    protected abstract string? ExactCollation { get; }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>();
        // By name, so a new value in the middle of an enum does not change what the old rows mean, and a person can read the table.
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Product>().Property(p => p.SearchName).UseCollation(ExactCollation);
        modelBuilder.Entity<Order>().Property(o => o.SearchEmail).UseCollation(ExactCollation);
        // The tables write their rules as "[Price] > 0". Entity Framework hands such a text to the database as it is, and each engine has
        // its own marks around a name.
        var sql = Database.GetService<ISqlGenerationHelper>();
        foreach (var table in modelBuilder.Model.GetEntityTypes())
            foreach (var rule in table.GetCheckConstraints().ToArray())
            {
                table.RemoveCheckConstraint(rule.ModelName);
                table.AddCheckConstraint(rule.ModelName, columnName().Replace(rule.Sql, name => sql.DelimitIdentifier(name.Groups[1].Value)));
            }
    }

    [GeneratedRegex(@"\[(\w+)\]")]
    private static partial Regex columnName();
}

public class SqliteDb(DbContextOptions<SqliteDb> options) : AppDb(options)
{
    protected override string? ExactCollation => null;
}

public class PostgresDb(DbContextOptions<PostgresDb> options) : AppDb(options)
{
    protected override string ExactCollation => "C";
}

public class SqlServerDb(DbContextOptions<SqlServerDb> options) : AppDb(options)
{
    protected override string ExactCollation => "Latin1_General_100_BIN2";
}

public class MySqlDb(DbContextOptions<MySqlDb> options) : AppDb(options)
{
    protected override string ExactCollation => "utf8mb4_bin";
}
