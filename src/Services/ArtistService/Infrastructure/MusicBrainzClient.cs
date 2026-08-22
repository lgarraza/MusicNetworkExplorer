using System.Globalization;
using System.Net.Http.Json;

namespace MusicNetworkExplorer.ArtistService.Infrastructure;

public record MusicBrainzCrawlResult(MusicBrainzArtistDetail Artist, List<MusicBrainzRelation> BandMemberships);

public record MusicBrainzArtistCandidate(string MbId, string Name, DateOnly? BirthDate, int Score);

public interface IMusicBrainzClient
{
    Task<MusicBrainzCrawlResult?> GetArtistAsync(string artistName, CancellationToken cancellationToken = default);
    Task<MusicBrainzCrawlResult?> GetArtistByIdAsync(string mbid, CancellationToken cancellationToken = default);
    Task<MusicBrainzLifeSpan?> GetLifeSpanAsync(string mbid, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MusicBrainzArtistCandidate>> SearchArtistCandidatesAsync(string query, CancellationToken cancellationToken = default);
}

public class MusicBrainzClient : IMusicBrainzClient
{
    private const string MemberOfBandRelationType = "member of band";
    private const string PersonType = "Person";
    private const string BackwardDirection = "backward";
    private static readonly TimeSpan MinRequestInterval = TimeSpan.FromSeconds(1);
    private static readonly SemaphoreSlim RateLimitGate = new(1, 1);
    private static DateTime _lastRequestUtc = DateTime.MinValue;

    private readonly HttpClient _httpClient;
    private readonly ILogger<MusicBrainzClient> _logger;

    public MusicBrainzClient(HttpClient httpClient, ILogger<MusicBrainzClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<MusicBrainzCrawlResult?> GetArtistAsync(string artistName, CancellationToken cancellationToken = default)
    {
        try
        {
            var searchResult = await SearchArtistAsync(artistName, cancellationToken);
            var topScore = searchResult?.Artists.Select(a => (int?)a.Score).Max();
            var bestMatch = searchResult?.Artists
                .Where(a => a.Score == topScore)
                .OrderBy(a => a.Type == PersonType ? 0 : 1)
                .FirstOrDefault();

            if (bestMatch is null)
            {
                _logger.LogWarning("No MusicBrainz match found for artist {ArtistName}", artistName);
                return null;
            }

            return await BuildCrawlResultAsync(bestMatch.Id, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while crawling MusicBrainz for artist {ArtistName}", artistName);
            return null;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Timeout while crawling MusicBrainz for artist {ArtistName}", artistName);
            return null;
        }
    }

    public async Task<MusicBrainzCrawlResult?> GetArtistByIdAsync(string mbid, CancellationToken cancellationToken = default)
    {
        try
        {
            return await BuildCrawlResultAsync(mbid, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while crawling MusicBrainz for artist id {ArtistMbId}", mbid);
            return null;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Timeout while crawling MusicBrainz for artist id {ArtistMbId}", mbid);
            return null;
        }
    }

    public async Task<IReadOnlyList<MusicBrainzArtistCandidate>> SearchArtistCandidatesAsync(string query, CancellationToken cancellationToken = default)
    {
        try
        {
            var searchResult = await SearchArtistAsync(query, cancellationToken);
            if (searchResult is null)
            {
                return Array.Empty<MusicBrainzArtistCandidate>();
            }

            return searchResult.Artists
                .Where(a => string.Equals(a.Type, PersonType, StringComparison.OrdinalIgnoreCase))
                .Select(a => new MusicBrainzArtistCandidate(a.Id, a.Name, ParsePartialDate(a.LifeSpan?.Begin), a.Score))
                .ToList();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while searching MusicBrainz artist candidates for {Query}", query);
            return Array.Empty<MusicBrainzArtistCandidate>();
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Timeout while searching MusicBrainz artist candidates for {Query}", query);
            return Array.Empty<MusicBrainzArtistCandidate>();
        }
    }

    public async Task<MusicBrainzLifeSpan?> GetLifeSpanAsync(string mbid, CancellationToken cancellationToken = default)
    {
        try
        {
            await ThrottleAsync(cancellationToken);

            var url = $"artist/{mbid}?fmt=json";
            var detail = await _httpClient.GetFromJsonAsync<MusicBrainzArtistDetail>(url, cancellationToken);
            return detail?.LifeSpan;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while fetching life-span for MusicBrainz artist {ArtistMbId}", mbid);
            return null;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Timeout while fetching life-span for MusicBrainz artist {ArtistMbId}", mbid);
            return null;
        }
    }

    private async Task<MusicBrainzCrawlResult?> BuildCrawlResultAsync(string mbid, CancellationToken cancellationToken)
    {
        var detail = await GetArtistDetailAsync(mbid, cancellationToken);
        if (detail is null)
        {
            _logger.LogWarning("MusicBrainz detail lookup returned nothing for artist {ArtistMbId}", mbid);
            return null;
        }

        var bandRelations = detail.Relations
            .Where(r => r.Artist is not null
                && r.Type.Equals(MemberOfBandRelationType, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(r.Direction, BackwardDirection, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new MusicBrainzCrawlResult(detail, bandRelations);
    }

    private async Task<MusicBrainzSearchResponse?> SearchArtistAsync(string artistName, CancellationToken cancellationToken)
    {
        await ThrottleAsync(cancellationToken);

        var url = $"artist?query={Uri.EscapeDataString(artistName)}&limit=50&fmt=json";
        return await _httpClient.GetFromJsonAsync<MusicBrainzSearchResponse>(url, cancellationToken);
    }

    private async Task<MusicBrainzArtistDetail?> GetArtistDetailAsync(string mbid, CancellationToken cancellationToken)
    {
        await ThrottleAsync(cancellationToken);

        var url = $"artist/{mbid}?inc=artist-rels&fmt=json";
        return await _httpClient.GetFromJsonAsync<MusicBrainzArtistDetail>(url, cancellationToken);
    }

    private static async Task ThrottleAsync(CancellationToken cancellationToken)
    {
        await RateLimitGate.WaitAsync(cancellationToken);
        try
        {
            var elapsed = DateTime.UtcNow - _lastRequestUtc;
            if (elapsed < MinRequestInterval)
            {
                await Task.Delay(MinRequestInterval - elapsed, cancellationToken);
            }

            _lastRequestUtc = DateTime.UtcNow;
        }
        finally
        {
            RateLimitGate.Release();
        }
    }

    public static DateOnly? ParsePartialDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var full))
        {
            return full;
        }

        if (DateOnly.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var yearMonth))
        {
            return yearMonth;
        }

        if (DateOnly.TryParseExact(value, "yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var year))
        {
            return year;
        }

        return null;
    }
}
