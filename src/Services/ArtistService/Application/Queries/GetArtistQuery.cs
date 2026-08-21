using MediatR;
using MusicNetworkExplorer.ArtistService.Application.DTOs;

namespace MusicNetworkExplorer.ArtistService.Application.Queries;

public record GetArtistQuery(string Name, bool ForceFresh = false, int BandLimit = 50) : IRequest<ArtistDto?>;
