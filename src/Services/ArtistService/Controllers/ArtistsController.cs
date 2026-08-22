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

    [HttpGet("search")]
    public async Task<IActionResult> SearchArtists(
        [FromQuery] string q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest("Search query is required.");
        }

        if (q.Trim().Length < 3)
        {
            return BadRequest("Query must be at least 3 characters.");
        }

        try
        {
            var query = new SearchArtistsQuery(q, page, pageSize);
            var result = await _mediator.Send(query, cancellationToken);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for artists with query {Query}", q);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while searching for artists.");
        }
    }

    [HttpGet("{mbId}")]
    public async Task<IActionResult> GetArtist(
        string mbId,
        [FromQuery] bool fresh = false,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(mbId))
        {
            return BadRequest("MusicBrainz ID is required.");
        }

        try
        {
            var query = new GetArtistByIdQuery(mbId, fresh, limit);
            var result = await _mediator.Send(query, cancellationToken);

            return result is null ? NotFound() : Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving artist with MBId {MbId}", mbId);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while retrieving the artist.");
        }
    }
}
