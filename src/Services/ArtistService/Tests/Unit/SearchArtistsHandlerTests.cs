using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MusicNetworkExplorer.ArtistService.Application.Handlers;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Tests.Unit;

public class SearchArtistsHandlerTests
{
    private static ServiceProvider BuildProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<ArtistContext>(options => options.UseInMemoryDatabase(dbName));
        return services.BuildServiceProvider();
    }

    private static Mock<IMusicBrainzClient> NoCandidatesClient()
    {
        var mock = new Mock<IMusicBrainzClient>();
        mock.Setup(m => m.SearchArtistCandidatesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MusicBrainzArtistCandidate>());
        return mock;
    }

    [Fact]
    public async Task Handle_ReturnsPartialCaseInsensitiveMatches_OrderedByRelevanceThenAlphabetically()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var provider = BuildProvider(dbName);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        context.Artists.AddRange(
            new Artist { MbId = "a1", Name = "Freddie Mercury", FetchedAt = DateTime.UtcNow },
            new Artist { MbId = "a2", Name = "Mercury Rev", FetchedAt = DateTime.UtcNow },
            new Artist { MbId = "a3", Name = "mercury", FetchedAt = DateTime.UtcNow },
            new Artist { MbId = "a4", Name = "Someone Else", FetchedAt = DateTime.UtcNow });
        await context.SaveChangesAsync();

        var musicBrainzMock = NoCandidatesClient();
        var handler = new SearchArtistsHandler(context, musicBrainzMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var result = await handler.Handle(new SearchArtistsQuery("mercury", 1, 10), CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(3, result.Results.Count);
        Assert.Equal("mercury", result.Results[0].Name);
        Assert.Equal("Freddie Mercury", result.Results[1].Name);
        Assert.Equal("Mercury Rev", result.Results[2].Name);
    }

    [Fact]
    public async Task Handle_PaginatesResults()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var provider = BuildProvider(dbName);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        for (var i = 0; i < 15; i++)
        {
            context.Artists.Add(new Artist { MbId = $"artist-{i}", Name = $"Queen Member {i:00}", FetchedAt = DateTime.UtcNow });
        }
        await context.SaveChangesAsync();

        var musicBrainzMock = NoCandidatesClient();
        var handler = new SearchArtistsHandler(context, musicBrainzMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var page1 = await handler.Handle(new SearchArtistsQuery("queen", 1, 10), CancellationToken.None);
        var page2 = await handler.Handle(new SearchArtistsQuery("queen", 2, 10), CancellationToken.None);

        Assert.Equal(15, page1.TotalCount);
        Assert.Equal(10, page1.Results.Count);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(5, page2.Results.Count);
    }

    [Fact]
    public async Task Handle_MergesMusicBrainzCandidates_WhenNoLocalMatches()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var provider = BuildProvider(dbName);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(m => m.SearchArtistCandidatesAsync("brand new", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MusicBrainzArtistCandidate>
            {
                new("crawled-mbid", "Brand New Artist", null, 100),
            });

        var handler = new SearchArtistsHandler(context, musicBrainzMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var result = await handler.Handle(new SearchArtistsQuery("brand new", 1, 10), CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("crawled-mbid", result.Results[0].MbId);
        Assert.Null(result.Results[0].BandCount);
    }

    [Fact]
    public async Task Handle_ReturnsEmpty_WhenNoLocalMatchesAndMusicBrainzFindsNothing()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var provider = BuildProvider(dbName);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var musicBrainzMock = NoCandidatesClient();
        var handler = new SearchArtistsHandler(context, musicBrainzMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var result = await handler.Handle(new SearchArtistsQuery("nobody", 1, 10), CancellationToken.None);

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Results);
    }

    [Fact]
    public async Task Handle_MergesLocalAndMusicBrainzCandidates_WithoutDuplicatingCachedArtist()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var provider = BuildProvider(dbName);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        context.Artists.Add(new Artist { MbId = "bowie-mbid", Name = "David Bowie", ImageUrl = "bowie.jpg", FetchedAt = DateTime.UtcNow });
        await context.SaveChangesAsync();

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(m => m.SearchArtistCandidatesAsync("david", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MusicBrainzArtistCandidate>
            {
                new("bowie-mbid", "David Bowie", null, 100),
                new("byrne-mbid", "David Byrne", null, 95),
                new("gilmour-mbid", "David Gilmour", null, 90),
            });

        var handler = new SearchArtistsHandler(context, musicBrainzMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var result = await handler.Handle(new SearchArtistsQuery("david", 1, 10), CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        var bowie = result.Results.Single(r => r.MbId == "bowie-mbid");
        Assert.Equal("bowie.jpg", bowie.ImageUrl);
        Assert.Equal(0, bowie.BandCount);

        var byrne = result.Results.Single(r => r.MbId == "byrne-mbid");
        Assert.Null(byrne.BandCount);
        Assert.Null(byrne.ImageUrl);
    }
}
