using MediatR;
using MusicNetworkExplorer.ArtistService.Application.DTOs;

namespace MusicNetworkExplorer.ArtistService.Application.Queries;

public record SearchArtistsQuery(string Query, int Page = 1, int PageSize = 10) : IRequest<SearchArtistsResponse>;
