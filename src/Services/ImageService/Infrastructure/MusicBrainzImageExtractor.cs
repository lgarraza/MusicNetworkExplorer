using System.Text.Json;

namespace MusicNetworkExplorer.ImageService.Infrastructure;

public interface IMusicBrainzImageExtractor
{
    Task<string?> GetImageUrlAsync(string mbId, CancellationToken cancellationToken = default);
}

public class MusicBrainzImageExtractor : IMusicBrainzImageExtractor
{
    private const string ImageRelationType = "image";
    private const string WikipediaRelationType = "wikipedia";
    private const string WikidataRelationType = "wikidata";
    private const string CommonsFileMarker = "/wiki/File:";
    private static readonly TimeSpan MinRequestInterval = TimeSpan.FromSeconds(1);
    private static readonly SemaphoreSlim RateLimitGate = new(1, 1);
    private static DateTime _lastRequestUtc = DateTime.MinValue;

    private readonly HttpClient _musicBrainzClient;
    private readonly HttpClient _externalMetadataClient;
    private readonly ILogger<MusicBrainzImageExtractor> _logger;

    public MusicBrainzImageExtractor(IHttpClientFactory httpClientFactory, ILogger<MusicBrainzImageExtractor> logger)
    {
        _musicBrainzClient = httpClientFactory.CreateClient("MusicBrainz");
        _externalMetadataClient = httpClientFactory.CreateClient("ExternalMetadata");
        _logger = logger;
    }

    public async Task<string?> GetImageUrlAsync(string mbId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await FetchUrlRelsAsync(mbId, cancellationToken);
            if (response is null)
            {
                return null;
            }

            var imageRelation = FindRelation(response, ImageRelationType);
            var commonsImageUrl = ToCommonsFilePath(imageRelation?.Url?.Resource);
            if (commonsImageUrl is not null)
            {
                return commonsImageUrl;
            }

            var wikipediaRelation = FindRelation(response, WikipediaRelationType);
            if (wikipediaRelation?.Url?.Resource is not null)
            {
                var wikipediaImageUrl = await ResolveWikipediaImageAsync(wikipediaRelation.Url.Resource, cancellationToken);
                if (wikipediaImageUrl is not null)
                {
                    return wikipediaImageUrl;
                }
            }

            var wikidataRelation = FindRelation(response, WikidataRelationType);
            if (wikidataRelation?.Url?.Resource is not null)
            {
                return await ResolveWikidataImageAsync(wikidataRelation.Url.Resource, cancellationToken);
            }

            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Failed to extract image for MusicBrainz entity {MbId}", mbId);
            return null;
        }
    }

    private static MusicBrainzUrlRelation? FindRelation(MusicBrainzUrlRelsResponse response, string type)
    {
        return response.Relations.FirstOrDefault(r => string.Equals(r.Type, type, StringComparison.OrdinalIgnoreCase));
    }

    private static string? ToCommonsFilePath(string? commonsFileUrl)
    {
        if (commonsFileUrl is null)
        {
            return null;
        }

        var index = commonsFileUrl.IndexOf(CommonsFileMarker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        var fileName = commonsFileUrl[(index + CommonsFileMarker.Length)..];
        return string.IsNullOrWhiteSpace(fileName) ? null : $"https://commons.wikimedia.org/wiki/Special:FilePath/{fileName}";
    }

    private static string ToCommonsFilePathFromFileName(string fileName)
    {
        return $"https://commons.wikimedia.org/wiki/Special:FilePath/{Uri.EscapeDataString(fileName.Replace(' ', '_'))}";
    }

    private async Task<string?> ResolveWikipediaImageAsync(string wikipediaArticleUrl, CancellationToken cancellationToken)
    {
        try
        {
            var articleUri = new Uri(wikipediaArticleUrl);
            var title = articleUri.Segments.LastOrDefault()?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(title))
            {
                return null;
            }

            var summaryUrl = $"https://{articleUri.Host}/api/rest_v1/page/summary/{title}";
            var summary = await _externalMetadataClient.GetFromJsonAsync<WikipediaSummaryResponse>(summaryUrl, cancellationToken);
            return summary?.Thumbnail?.Source ?? summary?.OriginalImage?.Source;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException)
        {
            _logger.LogWarning(ex, "Failed to resolve Wikipedia image from {WikipediaUrl}", wikipediaArticleUrl);
            return null;
        }
    }

    private async Task<string?> ResolveWikidataImageAsync(string wikidataUrl, CancellationToken cancellationToken)
    {
        try
        {
            var uri = new Uri(wikidataUrl);
            var qid = uri.Segments.LastOrDefault()?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(qid))
            {
                return null;
            }

            var entityUrl = $"https://www.wikidata.org/wiki/Special:EntityData/{qid}.json";
            using var httpResponse = await _externalMetadataClient.GetAsync(entityUrl, cancellationToken);
            if (!httpResponse.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await httpResponse.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty("entities", out var entities)
                || !entities.TryGetProperty(qid, out var entity)
                || !entity.TryGetProperty("claims", out var claims)
                || !claims.TryGetProperty("P18", out var imageClaims)
                || imageClaims.GetArrayLength() == 0)
            {
                return null;
            }

            var fileName = imageClaims[0]
                .GetProperty("mainsnak")
                .GetProperty("datavalue")
                .GetProperty("value")
                .GetString();

            return string.IsNullOrWhiteSpace(fileName) ? null : ToCommonsFilePathFromFileName(fileName);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException or JsonException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Failed to resolve Wikidata image from {WikidataUrl}", wikidataUrl);
            return null;
        }
    }

    private async Task<MusicBrainzUrlRelsResponse?> FetchUrlRelsAsync(string mbId, CancellationToken cancellationToken)
    {
        await RateLimitGate.WaitAsync(cancellationToken);
        try
        {
            var elapsed = DateTime.UtcNow - _lastRequestUtc;
            if (elapsed < MinRequestInterval)
            {
                await Task.Delay(MinRequestInterval - elapsed, cancellationToken);
            }

            var url = $"artist/{mbId}?inc=url-rels&fmt=json";
            var response = await _musicBrainzClient.GetFromJsonAsync<MusicBrainzUrlRelsResponse>(url, cancellationToken);
            return response;
        }
        finally
        {
            _lastRequestUtc = DateTime.UtcNow;
            RateLimitGate.Release();
        }
    }
}
