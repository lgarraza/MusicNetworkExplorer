using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MusicNetworkExplorer.ImageService.Infrastructure;

namespace MusicNetworkExplorer.ImageService.Tests.Unit;

public class MusicBrainzImageExtractorTests
{
    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses;

        public FakeHttpMessageHandler(params HttpResponseMessage[] responses)
        {
            _responses = new Queue<HttpResponseMessage>(responses);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responses.Dequeue());
        }
    }

    private static HttpResponseMessage JsonResponse<T>(T payload)
    {
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(payload) };
    }

    private static IHttpClientFactory BuildFactory(HttpClient musicBrainzClient, HttpClient externalMetadataClient)
    {
        var factoryMock = new Mock<IHttpClientFactory>();
        factoryMock.Setup(f => f.CreateClient("MusicBrainz")).Returns(musicBrainzClient);
        factoryMock.Setup(f => f.CreateClient("ExternalMetadata")).Returns(externalMetadataClient);
        return factoryMock.Object;
    }

    [Fact]
    public async Task GetImageUrlAsync_ReturnsCommonsFilePath_WhenImageRelationExists()
    {
        var musicBrainzResponse = new MusicBrainzUrlRelsResponse
        {
            Relations = new List<MusicBrainzUrlRelation>
            {
                new()
                {
                    Type = "image",
                    Url = new MusicBrainzUrl { Resource = "https://commons.wikimedia.org/wiki/File:Freddie_Mercury_1977.jpg" },
                },
            },
        };

        var musicBrainzHandler = new FakeHttpMessageHandler(JsonResponse(musicBrainzResponse));
        var musicBrainzClient = new HttpClient(musicBrainzHandler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };
        var wikipediaClient = new HttpClient(new FakeHttpMessageHandler());

        var extractor = new MusicBrainzImageExtractor(
            BuildFactory(musicBrainzClient, wikipediaClient),
            NullLogger<MusicBrainzImageExtractor>.Instance);

        var result = await extractor.GetImageUrlAsync("some-mbid");

        Assert.Equal("https://commons.wikimedia.org/wiki/Special:FilePath/Freddie_Mercury_1977.jpg", result);
    }

    [Fact]
    public async Task GetImageUrlAsync_FallsBackToWikipediaThumbnail_WhenNoImageRelation()
    {
        var musicBrainzResponse = new MusicBrainzUrlRelsResponse
        {
            Relations = new List<MusicBrainzUrlRelation>
            {
                new()
                {
                    Type = "wikipedia",
                    Url = new MusicBrainzUrl { Resource = "https://en.wikipedia.org/wiki/Freddie_Mercury" },
                },
            },
        };

        var wikipediaSummary = new WikipediaSummaryResponse
        {
            Thumbnail = new WikipediaImage { Source = "https://upload.wikimedia.org/thumb/freddie.jpg" },
        };

        var musicBrainzHandler = new FakeHttpMessageHandler(JsonResponse(musicBrainzResponse));
        var musicBrainzClient = new HttpClient(musicBrainzHandler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };

        var wikipediaHandler = new FakeHttpMessageHandler(JsonResponse(wikipediaSummary));
        var wikipediaClient = new HttpClient(wikipediaHandler);

        var extractor = new MusicBrainzImageExtractor(
            BuildFactory(musicBrainzClient, wikipediaClient),
            NullLogger<MusicBrainzImageExtractor>.Instance);

        var result = await extractor.GetImageUrlAsync("some-mbid");

        Assert.Equal("https://upload.wikimedia.org/thumb/freddie.jpg", result);
    }

    [Fact]
    public async Task GetImageUrlAsync_FallsBackToWikidataImageClaim_WhenNoImageOrWikipediaRelation()
    {
        var musicBrainzResponse = new MusicBrainzUrlRelsResponse
        {
            Relations = new List<MusicBrainzUrlRelation>
            {
                new()
                {
                    Type = "wikidata",
                    Url = new MusicBrainzUrl { Resource = "https://www.wikidata.org/wiki/Q15862" },
                },
            },
        };

        var wikidataJson = """
            {
              "entities": {
                "Q15862": {
                  "claims": {
                    "P18": [
                      { "mainsnak": { "datavalue": { "value": "Queen Rock Montreal 2.jpg" } } }
                    ]
                  }
                }
              }
            }
            """;

        var musicBrainzHandler = new FakeHttpMessageHandler(JsonResponse(musicBrainzResponse));
        var musicBrainzClient = new HttpClient(musicBrainzHandler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };

        var wikidataHandler = new FakeHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(wikidataJson) });
        var externalMetadataClient = new HttpClient(wikidataHandler);

        var extractor = new MusicBrainzImageExtractor(
            BuildFactory(musicBrainzClient, externalMetadataClient),
            NullLogger<MusicBrainzImageExtractor>.Instance);

        var result = await extractor.GetImageUrlAsync("some-mbid");

        Assert.Equal("https://commons.wikimedia.org/wiki/Special:FilePath/Queen_Rock_Montreal_2.jpg", result);
    }

    [Fact]
    public async Task GetImageUrlAsync_ReturnsNull_WhenNoUsableRelationsExist()
    {
        var musicBrainzResponse = new MusicBrainzUrlRelsResponse
        {
            Relations = new List<MusicBrainzUrlRelation>
            {
                new() { Type = "discogs", Url = new MusicBrainzUrl { Resource = "https://discogs.com/artist/1" } },
            },
        };

        var musicBrainzHandler = new FakeHttpMessageHandler(JsonResponse(musicBrainzResponse));
        var musicBrainzClient = new HttpClient(musicBrainzHandler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };
        var wikipediaClient = new HttpClient(new FakeHttpMessageHandler());

        var extractor = new MusicBrainzImageExtractor(
            BuildFactory(musicBrainzClient, wikipediaClient),
            NullLogger<MusicBrainzImageExtractor>.Instance);

        var result = await extractor.GetImageUrlAsync("some-mbid");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetImageUrlAsync_ReturnsNull_WhenMusicBrainzRequestFails()
    {
        var musicBrainzHandler = new FakeHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var musicBrainzClient = new HttpClient(musicBrainzHandler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };
        var wikipediaClient = new HttpClient(new FakeHttpMessageHandler());

        var extractor = new MusicBrainzImageExtractor(
            BuildFactory(musicBrainzClient, wikipediaClient),
            NullLogger<MusicBrainzImageExtractor>.Instance);

        var result = await extractor.GetImageUrlAsync("some-mbid");

        Assert.Null(result);
    }
}
