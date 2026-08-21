using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Tests.Unit;

public class MusicBrainzClientTests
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

    [Fact]
    public async Task GetArtistAsync_ParsesSearchAndDetailResponses_ReturningBandMemberships()
    {
        var searchResponse = new MusicBrainzSearchResponse
        {
            Artists = new List<MusicBrainzArtistSummary>
            {
                new() { Id = "artist-mbid", Name = "Freddie Mercury", Score = 100 },
                new() { Id = "other-mbid", Name = "Freddie Mercury (tribute)", Score = 40 }
            }
        };

        var detailResponse = new MusicBrainzArtistDetail
        {
            Id = "artist-mbid",
            Name = "Freddie Mercury",
            LifeSpan = new MusicBrainzLifeSpan { Begin = "1946-09-05", End = "1991-11-24", Ended = true },
            Relations = new List<MusicBrainzRelation>
            {
                new()
                {
                    Type = "member of band",
                    Begin = "1970",
                    End = "1991",
                    Ended = true,
                    Artist = new MusicBrainzRelatedArtist { Id = "queen-mbid", Name = "Queen" }
                },
                new()
                {
                    Type = "vocal",
                    Artist = new MusicBrainzRelatedArtist { Id = "someone-mbid", Name = "Someone" }
                }
            }
        };

        var handler = new FakeHttpMessageHandler(JsonResponse(searchResponse), JsonResponse(detailResponse));
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };
        var client = new MusicBrainzClient(httpClient, NullLogger<MusicBrainzClient>.Instance);

        var result = await client.GetArtistAsync("Freddie Mercury");

        Assert.NotNull(result);
        Assert.Equal("artist-mbid", result!.Artist.Id);
        Assert.Single(result.BandMemberships);
        Assert.Equal("Queen", result.BandMemberships[0].Artist!.Name);
    }

    [Fact]
    public async Task GetArtistAsync_PicksHighestScore_EvenWhenBetterPersonMatchScoresLower()
    {
        var searchResponse = new MusicBrainzSearchResponse
        {
            Artists = new List<MusicBrainzArtistSummary>
            {
                new() { Id = "queen-group-mbid", Name = "Queen", Type = "Group", Score = 100 },
                new() { Id = "unrelated-person-mbid", Name = "Some Unrelated Person", Type = "Person", Score = 73 }
            }
        };

        var detailResponse = new MusicBrainzArtistDetail { Id = "queen-group-mbid", Name = "Queen" };

        var handler = new FakeHttpMessageHandler(JsonResponse(searchResponse), JsonResponse(detailResponse));
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };
        var client = new MusicBrainzClient(httpClient, NullLogger<MusicBrainzClient>.Instance);

        var result = await client.GetArtistAsync("Queen");

        Assert.NotNull(result);
        Assert.Equal("queen-group-mbid", result!.Artist.Id);
    }

    [Fact]
    public async Task GetArtistAsync_PrefersPersonType_WhenTiedAtTopScore()
    {
        var searchResponse = new MusicBrainzSearchResponse
        {
            Artists = new List<MusicBrainzArtistSummary>
            {
                new() { Id = "group-mbid", Name = "Ambiguous Name", Type = "Group", Score = 100 },
                new() { Id = "person-mbid", Name = "Ambiguous Name", Type = "Person", Score = 100 }
            }
        };

        var detailResponse = new MusicBrainzArtistDetail { Id = "person-mbid", Name = "Ambiguous Name" };

        var handler = new FakeHttpMessageHandler(JsonResponse(searchResponse), JsonResponse(detailResponse));
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };
        var client = new MusicBrainzClient(httpClient, NullLogger<MusicBrainzClient>.Instance);

        var result = await client.GetArtistAsync("Ambiguous Name");

        Assert.NotNull(result);
        Assert.Equal("person-mbid", result!.Artist.Id);
    }

    [Fact]
    public async Task GetArtistAsync_ExcludesBackwardDirectionRelations()
    {
        var searchResponse = new MusicBrainzSearchResponse
        {
            Artists = new List<MusicBrainzArtistSummary>
            {
                new() { Id = "artist-mbid", Name = "Freddie Mercury", Type = "Person", Score = 100 }
            }
        };

        var detailResponse = new MusicBrainzArtistDetail
        {
            Id = "artist-mbid",
            Name = "Freddie Mercury",
            Relations = new List<MusicBrainzRelation>
            {
                new()
                {
                    Type = "member of band",
                    Direction = "forward",
                    Artist = new MusicBrainzRelatedArtist { Id = "queen-mbid", Name = "Queen" }
                },
                new()
                {
                    Type = "member of band",
                    Direction = "backward",
                    Artist = new MusicBrainzRelatedArtist { Id = "member-mbid", Name = "Some Band Member" }
                }
            }
        };

        var handler = new FakeHttpMessageHandler(JsonResponse(searchResponse), JsonResponse(detailResponse));
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://musicbrainz.org/ws/2/") };
        var client = new MusicBrainzClient(httpClient, NullLogger<MusicBrainzClient>.Instance);

        var result = await client.GetArtistAsync("Freddie Mercury");

        Assert.NotNull(result);
        Assert.Single(result!.BandMemberships);
        Assert.Equal("Queen", result.BandMemberships[0].Artist!.Name);
    }

    [Theory]
    [InlineData("1962-08-15", 1962, 8, 15)]
    [InlineData("1962-08", 1962, 8, 1)]
    [InlineData("1962", 1962, 1, 1)]
    public void ParsePartialDate_ParsesFullAndPartialDates(string input, int year, int month, int day)
    {
        var result = MusicBrainzClient.ParsePartialDate(input);

        Assert.Equal(new DateOnly(year, month, day), result);
    }

    [Fact]
    public void ParsePartialDate_ReturnsNull_WhenValueIsNullOrEmpty()
    {
        Assert.Null(MusicBrainzClient.ParsePartialDate(null));
        Assert.Null(MusicBrainzClient.ParsePartialDate(string.Empty));
    }
}
