using MediatR;
using MusicNetworkExplorer.ArtistService.Application.DTOs;

namespace MusicNetworkExplorer.ArtistService.Application.Queries;

public record GetArtistByIdQuery(string MbId, bool ForceFresh = false, int BandLimit = 50) : IRequest<ArtistDto?>;
