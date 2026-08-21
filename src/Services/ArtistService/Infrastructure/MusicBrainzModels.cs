using System.Text.Json.Serialization;

namespace MusicNetworkExplorer.ArtistService.Infrastructure;

public class MusicBrainzSearchResponse
{
    [JsonPropertyName("artists")]
    public List<MusicBrainzArtistSummary> Artists { get; set; } = new();
}

public class MusicBrainzArtistSummary
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("life-span")]
    public MusicBrainzLifeSpan? LifeSpan { get; set; }
}

public class MusicBrainzArtistDetail
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("life-span")]
    public MusicBrainzLifeSpan? LifeSpan { get; set; }

    [JsonPropertyName("relations")]
    public List<MusicBrainzRelation> Relations { get; set; } = new();
}

public class MusicBrainzLifeSpan
{
    [JsonPropertyName("begin")]
    public string? Begin { get; set; }

    [JsonPropertyName("end")]
    public string? End { get; set; }

    [JsonPropertyName("ended")]
    public bool? Ended { get; set; }
}

public class MusicBrainzRelation
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("begin")]
    public string? Begin { get; set; }

    [JsonPropertyName("end")]
    public string? End { get; set; }

    [JsonPropertyName("ended")]
    public bool? Ended { get; set; }

    [JsonPropertyName("direction")]
    public string? Direction { get; set; }

    [JsonPropertyName("artist")]
    public MusicBrainzRelatedArtist? Artist { get; set; }
}

public class MusicBrainzRelatedArtist
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("life-span")]
    public MusicBrainzLifeSpan? LifeSpan { get; set; }
}
