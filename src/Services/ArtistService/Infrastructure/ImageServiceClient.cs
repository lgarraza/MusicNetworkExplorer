using System.Net.Http.Json;

namespace MusicNetworkExplorer.ArtistService.Infrastructure;

public interface IImageServiceClient
{
    Task<string?> GetArtistImageUrlAsync(string artistMbId, string artistName, CancellationToken cancellationToken = default);
    Task<string?> GetBandImageUrlAsync(string bandMbId, string bandName, CancellationToken cancellationToken = default);
}

public class ImageServiceClient : IImageServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ImageServiceClient> _logger;

    public ImageServiceClient(HttpClient httpClient, ILogger<ImageServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<string?> GetArtistImageUrlAsync(string artistMbId, string artistName, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetFromJsonAsync<ImageServiceResponse>(
                $"api/images/artist/{artistMbId}?name={Uri.EscapeDataString(artistName)}",
                cancellationToken);

            return response?.ImageUrl;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "ImageService lookup failed for artist {ArtistMbId} ({ArtistName})", artistMbId, artistName);
            return null;
        }
    }

    public async Task<string?> GetBandImageUrlAsync(string bandMbId, string bandName, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetFromJsonAsync<ImageServiceResponse>(
                $"api/images/band/{bandMbId}?name={Uri.EscapeDataString(bandName)}",
                cancellationToken);

            return response?.ImageUrl;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "ImageService lookup failed for band {BandMbId} ({BandName})", bandMbId, bandName);
            return null;
        }
    }

    private record ImageServiceResponse(string? ImageUrl);
}
