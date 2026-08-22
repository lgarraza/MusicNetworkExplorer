using MediatR;
using MusicNetworkExplorer.ImageService.Application.Queries;
using MusicNetworkExplorer.ImageService.Infrastructure;

namespace MusicNetworkExplorer.ImageService.Application.Handlers;

public class GetArtistImageHandler : IRequestHandler<GetArtistImageQuery, string?>
{
    private readonly IMusicBrainzImageExtractor _extractor;
    private readonly ILogger<GetArtistImageHandler> _logger;

    public GetArtistImageHandler(IMusicBrainzImageExtractor extractor, ILogger<GetArtistImageHandler> logger)
    {
        _extractor = extractor;
        _logger = logger;
    }

    public async Task<string?> Handle(GetArtistImageQuery request, CancellationToken cancellationToken)
    {
        var imageUrl = await _extractor.GetImageUrlAsync(request.MbId, cancellationToken);
        if (imageUrl is null)
        {
            _logger.LogInformation("No image found for {MbId} ({Name})", request.MbId, request.Name);
        }

        return imageUrl;
    }
}
