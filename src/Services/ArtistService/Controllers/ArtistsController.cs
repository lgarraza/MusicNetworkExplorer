using MediatR;
using Microsoft.AspNetCore.Mvc;
using MusicNetworkExplorer.ArtistService.Application.Queries;

namespace MusicNetworkExplorer.ArtistService.Controllers;

[ApiController]
[Route("api/artists")]
public class ArtistsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ArtistsController> _logger;

    public ArtistsController(IMediator mediator, ILogger<ArtistsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet("{name}")]
    public async Task<IActionResult> GetArtist(
        string name,
        [FromQuery] bool fresh = false,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Artist name is required.");
        }

        try
        {
            var query = new GetArtistQuery(name, fresh, limit);
            var result = await _mediator.Send(query, cancellationToken);

            return result is null ? NotFound() : Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving artist {ArtistName}", name);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the artist.");
        }
    }
}
