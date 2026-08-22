using Microsoft.EntityFrameworkCore;
using MusicNetworkExplorer.ArtistService.Application.Handlers;
using MusicNetworkExplorer.ArtistService.Application.Services;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddArtistServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ArtistContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("ArtistDb")));

        services.AddScoped<IArtistCacheService, ArtistCacheService>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(GetArtistByIdHandler).Assembly));

        services.AddHttpClient<IMusicBrainzClient, MusicBrainzClient>((_, client) =>
        {
            var baseUrl = configuration["MusicBrainz:BaseUrl"] ?? "https://musicbrainz.org/ws/2/";
            var userAgent = configuration["MusicBrainz:UserAgent"] ?? "MusicNetworkExplorer/1.0";

            client.BaseAddress = new Uri(baseUrl);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        });

        services.AddHttpClient<IImageServiceClient, ImageServiceClient>((_, client) =>
        {
            var baseUrl = configuration["ImageService:BaseUrl"] ?? "http://localhost:5052/";
            client.BaseAddress = new Uri(baseUrl);
        });

        return services;
    }
}
