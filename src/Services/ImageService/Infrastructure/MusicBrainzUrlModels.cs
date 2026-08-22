using System.Text.Json.Serialization;

namespace MusicNetworkExplorer.ImageService.Infrastructure;

public class MusicBrainzUrlRelsResponse
{
    [JsonPropertyName("relations")]
    public List<MusicBrainzUrlRelation> Relations { get; set; } = new();
}

public class MusicBrainzUrlRelation
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("url")]
    public MusicBrainzUrl? Url { get; set; }
}

public class MusicBrainzUrl
{
    [JsonPropertyName("resource")]
    public string? Resource { get; set; }
}

public class WikipediaSummaryResponse
{
    [JsonPropertyName("thumbnail")]
    public WikipediaImage? Thumbnail { get; set; }

    [JsonPropertyName("originalimage")]
    public WikipediaImage? OriginalImage { get; set; }
}

public class WikipediaImage
{
    [JsonPropertyName("source")]
    public string? Source { get; set; }
}
