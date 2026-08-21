using Microsoft.EntityFrameworkCore;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Application.Services;

public class ArtistCacheService : IArtistCacheService
{
    private readonly ArtistContext _context;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ArtistCacheService> _logger;

    public ArtistCacheService(ArtistContext context, IServiceScopeFactory scopeFactory, ILogger<ArtistCacheService> logger)
    {
        _context = context;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public Task<Artist?> FindByMbIdAsync(string mbId, CancellationToken cancellationToken)
    {
        return _context.Artists
            .Include(a => a.Memberships)
                .ThenInclude(m => m.Band)
            .FirstOrDefaultAsync(a => a.MbId == mbId, cancellationToken);
    }

    public Task<Artist?> FindByNameAsync(string name, CancellationToken cancellationToken)
    {
        var loweredName = name.ToLowerInvariant();

        return _context.Artists
            .Include(a => a.Memberships)
                .ThenInclude(m => m.Band)
            .Where(a => a.Name.ToLower() == loweredName)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Artist> UpsertAsync(MusicBrainzCrawlResult crawlResult, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var detail = crawlResult.Artist;

        var artist = await FindByMbIdAsync(detail.Id, cancellationToken);

        if (artist is null)
        {
            artist = new Artist { MbId = detail.Id };
            _context.Artists.Add(artist);
        }

        artist.Name = detail.Name;
        artist.BirthDate = MusicBrainzClient.ParsePartialDate(detail.LifeSpan?.Begin);
        artist.FetchedAt = now;

        foreach (var relation in crawlResult.BandMemberships)
        {
            var bandInfo = relation.Artist!;

            var band = await _context.Bands.FindAsync(new object[] { bandInfo.Id }, cancellationToken);
            if (band is null)
            {
                band = new Band { MbId = bandInfo.Id };
                _context.Bands.Add(band);
            }

            band.Name = bandInfo.Name;
            band.Founded = MusicBrainzClient.ParsePartialDate(bandInfo.LifeSpan?.Begin);
            band.Dissolved = MusicBrainzClient.ParsePartialDate(bandInfo.LifeSpan?.End);
            band.FetchedAt = now;

            var membership = artist.Memberships.FirstOrDefault(m => m.BandMbId == band.MbId);
            if (membership is null)
            {
                membership = new Membership { ArtistMbId = artist.MbId, BandMbId = band.MbId };
                _context.Memberships.Add(membership);
            }

            membership.JoinDate = MusicBrainzClient.ParsePartialDate(relation.Begin);
            membership.LeaveDate = relation.Ended == true ? MusicBrainzClient.ParsePartialDate(relation.End) : null;
            membership.Band = band;
        }

        var currentBandIds = crawlResult.BandMemberships.Select(r => r.Artist!.Id).ToHashSet();
        var staleMemberships = artist.Memberships.Where(m => !currentBandIds.Contains(m.BandMbId)).ToList();
        foreach (var stale in staleMemberships)
        {
            artist.Memberships.Remove(stale);
            _context.Memberships.Remove(stale);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return artist;
    }

    public void QueueImageFetch(string artistMbId, string artistName)
    {
        _ = FetchAndPersistImageAsync(artistMbId, artistName);
    }

    private async Task FetchAndPersistImageAsync(string artistMbId, string artistName)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var imageClient = scope.ServiceProvider.GetRequiredService<IImageServiceClient>();
            var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

            var imageUrl = await imageClient.GetArtistImageUrlAsync(artistMbId, artistName);
            if (string.IsNullOrEmpty(imageUrl))
            {
                return;
            }

            var artistEntity = await context.Artists.FindAsync(artistMbId);
            if (artistEntity is not null)
            {
                artistEntity.ImageUrl = imageUrl;
                await context.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Background image fetch failed for artist {ArtistMbId}", artistMbId);
        }
    }

    public ArtistDto MapToDto(Artist artist, int limit)
    {
        var bands = artist.Memberships
            .OrderByDescending(m => m.JoinDate)
            .Take(limit)
            .Select(m => new BandMembershipDto(
                m.Band.MbId,
                m.Band.Name,
                m.Band.Founded,
                m.Band.Dissolved,
                m.JoinDate,
                m.LeaveDate))
            .ToList();

        return new ArtistDto(artist.MbId, artist.Name, artist.BirthDate, artist.ImageUrl, artist.FetchedAt, bands);
    }
}
