using MediatR;
using Microsoft.EntityFrameworkCore;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Application.Handlers;

public class GetArtistHandler : IRequestHandler<GetArtistQuery, ArtistDto?>
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    private readonly ArtistContext _context;
    private readonly IMusicBrainzClient _musicBrainzClient;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GetArtistHandler> _logger;

    public GetArtistHandler(
        ArtistContext context,
        IMusicBrainzClient musicBrainzClient,
        IServiceScopeFactory scopeFactory,
        ILogger<GetArtistHandler> logger)
    {
        _context = context;
        _musicBrainzClient = musicBrainzClient;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<ArtistDto?> Handle(GetArtistQuery request, CancellationToken cancellationToken)
    {
        var normalizedName = request.Name.Trim();

        var existing = await FindByNameAsync(normalizedName, cancellationToken);
        var isFresh = existing is not null && DateTime.UtcNow - existing.FetchedAt < CacheDuration;

        if (existing is not null && isFresh && !request.ForceFresh)
        {
            _logger.LogInformation("Returning cached artist {ArtistName} (fetched at {FetchedAt})", existing.Name, existing.FetchedAt);
            return MapToDto(existing, request.BandLimit);
        }

        var crawlResult = await _musicBrainzClient.GetArtistAsync(normalizedName, cancellationToken);
        if (crawlResult is null)
        {
            if (existing is not null)
            {
                _logger.LogWarning("MusicBrainz crawl failed for {ArtistName}; returning stale cached data", normalizedName);
                return MapToDto(existing, request.BandLimit);
            }

            _logger.LogWarning("Artist {ArtistName} not found locally or on MusicBrainz", normalizedName);
            return null;
        }

        var artist = await UpsertArtistAsync(crawlResult, cancellationToken);

        if (string.IsNullOrEmpty(artist.ImageUrl))
        {
            _ = FetchAndPersistImageAsync(artist.MbId, artist.Name);
        }

        return MapToDto(artist, request.BandLimit);
    }

    private Task<Artist?> FindByNameAsync(string name, CancellationToken cancellationToken)
    {
        var loweredName = name.ToLowerInvariant();

        return _context.Artists
            .Include(a => a.Memberships)
                .ThenInclude(m => m.Band)
            .Where(a => a.Name.ToLower() == loweredName)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Artist> UpsertArtistAsync(MusicBrainzCrawlResult crawlResult, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var detail = crawlResult.Artist;

        var artist = await _context.Artists
            .Include(a => a.Memberships)
                .ThenInclude(m => m.Band)
            .FirstOrDefaultAsync(a => a.MbId == detail.Id, cancellationToken);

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

            var band = await _context.Bands.FirstOrDefaultAsync(b => b.MbId == bandInfo.Id, cancellationToken);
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

    private static ArtistDto MapToDto(Artist artist, int limit)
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
