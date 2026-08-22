using MediatR;

namespace MusicNetworkExplorer.ImageService.Application.Queries;

public record GetArtistImageQuery(string MbId, string Name) : IRequest<string?>;
