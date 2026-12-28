using LetsShop.Common.Services.Maintenance;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Catalog.Services.Pictures;

internal static class PicturesRegistration
{
    /// <summary>Registers the pictures of the products, and what makes them out of an upload.</summary>
    public static IServiceCollection AddPictures(this IServiceCollection services) => services
        .AddSingleton<PictureGate>() // one for the server, because it counts
        .AddSingleton<IPictureProcessor, PictureProcessor>()
        .AddScoped<PictureCleanUpService>()
        .AddScoped<ICleanUpService>(s => s.GetRequiredService<PictureCleanUpService>())
        .AddScoped<IPictureService, PictureService>();
}
