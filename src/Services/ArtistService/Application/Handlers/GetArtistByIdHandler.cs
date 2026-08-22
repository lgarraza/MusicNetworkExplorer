using MediatR;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Application.Services;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Application.Handlers;

public class GetArtistByIdHandler : IRequestHandler<GetArtistByIdQuery, ArtistDto?>
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    private readonly IArtistCacheService _cache;
    private readonly IMusicBrainzClient _musicBrainzClient;
    private readonly ILogger<GetArtistByIdHandler> _logger;

    public GetArtistByIdHandler(IArtistCacheService cache, IMusicBrainzClient musicBrainzClient, ILogger<GetArtistByIdHandler> logger)
    {
        _cache = cache;
        _musicBrainzClient = musicBrainzClient;
        _logger = logger;
    }

    public async Task<ArtistDto?> Handle(GetArtistByIdQuery request, CancellationToken cancellationToken)
    {
        var mbId = request.MbId.Trim();

        var existing = await _cache.FindByMbIdAsync(mbId, cancellationToken);
        var isFresh = existing is not null && DateTime.UtcNow - existing.FetchedAt < CacheDuration;

        if (existing is not null && isFresh && !request.ForceFresh)
        {
            _logger.LogInformation("Returning cached artist {ArtistMbId} (fetched at {FetchedAt})", existing.MbId, existing.FetchedAt);

            if (string.IsNullOrEmpty(existing.ImageUrl))
            {
                _cache.QueueImageFetch(existing.MbId, existing.Name);
            }

            return _cache.MapToDto(existing, request.BandLimit);
        }

        var crawlResult = await _musicBrainzClient.GetArtistByIdAsync(mbId, cancellationToken);
        if (crawlResult is null)
        {
            if (existing is not null)
            {
                _logger.LogWarning("MusicBrainz crawl failed for {ArtistMbId}; returning stale cached data", mbId);
                return _cache.MapToDto(existing, request.BandLimit);
            }

            _logger.LogWarning("Artist {ArtistMbId} not found locally or on MusicBrainz", mbId);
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
