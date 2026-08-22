using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Application.Services;

public interface IArtistCacheService
{
    Task<Artist?> FindByMbIdAsync(string mbId, CancellationToken cancellationToken);
    Task<Artist?> FindByNameAsync(string name, CancellationToken cancellationToken);
    Task<Artist> UpsertAsync(MusicBrainzCrawlResult crawlResult, CancellationToken cancellationToken);
    void QueueImageFetch(string artistMbId, string artistName);
    void QueueBandLifeSpanFetch(string bandMbId);
    void QueueBandImageFetch(string bandMbId, string bandName);
    ArtistDto MapToDto(Artist artist, int limit);
}
