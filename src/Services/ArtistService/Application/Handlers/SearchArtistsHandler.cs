using Microsoft.EntityFrameworkCore;
using MediatR;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Application.Handlers;

public class SearchArtistsHandler : IRequestHandler<SearchArtistsQuery, SearchArtistsResponse>
{
    private readonly ArtistContext _context;
    private readonly IMusicBrainzClient _musicBrainzClient;
    private readonly ILogger<SearchArtistsHandler> _logger;

    public SearchArtistsHandler(ArtistContext context, IMusicBrainzClient musicBrainzClient, ILogger<SearchArtistsHandler> logger)
    {
        _context = context;
        _musicBrainzClient = musicBrainzClient;
        _logger = logger;
    }

    public async Task<SearchArtistsResponse> Handle(SearchArtistsQuery request, CancellationToken cancellationToken)
    {
        var query = request.Query.Trim();
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var loweredQuery = query.ToLowerInvariant();

        var localMatches = await _context.Artists
            .Include(a => a.Memberships)
            .Where(a => a.Name.ToLower().Contains(loweredQuery))
            .ToListAsync(cancellationToken);

        var merged = new Dictionary<string, ArtistSearchResultDto>();
        foreach (var artist in localMatches)
        {
            merged[artist.MbId] = MapToSearchResult(artist);
        }

        var candidates = await _musicBrainzClient.SearchArtistCandidatesAsync(query, cancellationToken);
        foreach (var candidate in candidates)
        {
            if (merged.ContainsKey(candidate.MbId))
            {
                continue;
            }

            merged[candidate.MbId] = new ArtistSearchResultDto(candidate.MbId, candidate.Name, candidate.BirthDate, null, null);
        }

        var ordered = merged.Values
            .OrderBy(a => a.Name.Equals(query, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var totalCount = ordered.Count;
        var pagedResults = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new SearchArtistsResponse(pagedResults, totalCount, page, pageSize);
    }

    private static ArtistSearchResultDto MapToSearchResult(Artist artist)
    {
        return new ArtistSearchResultDto(artist.MbId, artist.Name, artist.BirthDate, artist.ImageUrl, artist.Memberships.Count);
    }
}
