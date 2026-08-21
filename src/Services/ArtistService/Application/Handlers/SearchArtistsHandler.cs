using MediatR;
using Microsoft.EntityFrameworkCore;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Application.Handlers;

public class SearchArtistsHandler : IRequestHandler<SearchArtistsQuery, SearchArtistsResponse>
{
    private readonly ArtistContext _context;
    private readonly IMediator _mediator;
    private readonly ILogger<SearchArtistsHandler> _logger;

    public SearchArtistsHandler(ArtistContext context, IMediator mediator, ILogger<SearchArtistsHandler> logger)
    {
        _context = context;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<SearchArtistsResponse> Handle(SearchArtistsQuery request, CancellationToken cancellationToken)
    {
        var query = request.Query.Trim();
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var loweredQuery = query.ToLowerInvariant();

        var matches = _context.Artists.Where(a => a.Name.ToLower().Contains(loweredQuery));
        var totalCount = await matches.CountAsync(cancellationToken);

        if (totalCount == 0 && page == 1)
        {
            return await SearchViaMusicBrainzFallbackAsync(query, page, pageSize, cancellationToken);
        }

        var pagedArtists = await matches
            .Include(a => a.Memberships)
            .OrderBy(a => a.Name.ToLower() == loweredQuery ? 0 : 1)
            .ThenBy(a => a.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var results = pagedArtists.Select(MapToSearchResult).ToList();
        return new SearchArtistsResponse(results, totalCount, page, pageSize);
    }

    private async Task<SearchArtistsResponse> SearchViaMusicBrainzFallbackAsync(
        string query, int page, int pageSize, CancellationToken cancellationToken)
    {
        _logger.LogInformation("No local matches for {Query}; falling back to a MusicBrainz crawl", query);

        var artistDto = await _mediator.Send(new GetArtistQuery(query), cancellationToken);
        if (artistDto is null)
        {
            return new SearchArtistsResponse(Array.Empty<ArtistSearchResultDto>(), 0, page, pageSize);
        }

        var result = new ArtistSearchResultDto(
            artistDto.MbId,
            artistDto.Name,
            artistDto.BirthDate,
            artistDto.ImageUrl,
            artistDto.Bands.Count);

        return new SearchArtistsResponse(new List<ArtistSearchResultDto> { result }, 1, page, pageSize);
    }

    private static ArtistSearchResultDto MapToSearchResult(Artist artist)
    {
        return new ArtistSearchResultDto(artist.MbId, artist.Name, artist.BirthDate, artist.ImageUrl, artist.Memberships.Count);
    }
}
