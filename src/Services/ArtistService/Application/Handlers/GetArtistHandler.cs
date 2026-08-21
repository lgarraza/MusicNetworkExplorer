using MediatR;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Application.Services;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Application.Handlers;

public class GetArtistHandler : IRequestHandler<GetArtistQuery, ArtistDto?>
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    private readonly IArtistCacheService _cache;
    private readonly IMusicBrainzClient _musicBrainzClient;
    private readonly ILogger<GetArtistHandler> _logger;

    public GetArtistHandler(IArtistCacheService cache, IMusicBrainzClient musicBrainzClient, ILogger<GetArtistHandler> logger)
    {
        _cache = cache;
        _musicBrainzClient = musicBrainzClient;
        _logger = logger;
    }

    public async Task<ArtistDto?> Handle(GetArtistQuery request, CancellationToken cancellationToken)
    {
        var normalizedName = request.Name.Trim();

        var existing = await _cache.FindByNameAsync(normalizedName, cancellationToken);
        var isFresh = existing is not null && DateTime.UtcNow - existing.FetchedAt < CacheDuration;

        if (existing is not null && isFresh && !request.ForceFresh)
        {
            _logger.LogInformation("Returning cached artist {ArtistName} (fetched at {FetchedAt})", existing.Name, existing.FetchedAt);
            return _cache.MapToDto(existing, request.BandLimit);
        }

        var crawlResult = await _musicBrainzClient.GetArtistAsync(normalizedName, cancellationToken);
        if (crawlResult is null)
        {
            if (existing is not null)
            {
                _logger.LogWarning("MusicBrainz crawl failed for {ArtistName}; returning stale cached data", normalizedName);
                return _cache.MapToDto(existing, request.BandLimit);
            }

            _logger.LogWarning("Artist {ArtistName} not found locally or on MusicBrainz", normalizedName);
            return null;
        }

        var artist = await _cache.UpsertAsync(crawlResult, cancellationToken);

        if (string.IsNullOrEmpty(artist.ImageUrl))
        {
            _cache.QueueImageFetch(artist.MbId, artist.Name);
        }

        return _cache.MapToDto(artist, request.BandLimit);
    }
}
