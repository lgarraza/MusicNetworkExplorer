using MediatR;
using Microsoft.AspNetCore.Mvc;
using MusicNetworkExplorer.ImageService.Application.Queries;

namespace MusicNetworkExplorer.ImageService.Controllers;

[ApiController]
[Route("api/images")]
public class ImagesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ImagesController> _logger;

    public ImagesController(IMediator mediator, ILogger<ImagesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet("artist/{mbId}")]
    public Task<IActionResult> GetArtistImage(string mbId, [FromQuery] string name, CancellationToken cancellationToken)
        => GetImageAsync(mbId, name, cancellationToken);

    [HttpGet("band/{mbId}")]
    public Task<IActionResult> GetBandImage(string mbId, [FromQuery] string name, CancellationToken cancellationToken)
        => GetImageAsync(mbId, name, cancellationToken);

    private async Task<IActionResult> GetImageAsync(string mbId, string name, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mbId))
        {
            return BadRequest("MusicBrainz ID is required.");
        }

        try
        {
            var imageUrl = await _mediator.Send(new GetArtistImageQuery(mbId, name ?? string.Empty), cancellationToken);
            return Ok(new { imageUrl });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving image for {MbId} ({Name})", mbId, name);
            return Ok(new { imageUrl = (string?)null });
        }
    }
}
