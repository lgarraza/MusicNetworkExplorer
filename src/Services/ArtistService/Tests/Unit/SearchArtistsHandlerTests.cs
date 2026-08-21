using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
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

        var mediatorMock = new Mock<IMediator>();
        var handler = new SearchArtistsHandler(context, mediatorMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var result = await handler.Handle(new SearchArtistsQuery("mercury", 1, 10), CancellationToken.None);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(3, result.Results.Count);
        Assert.Equal("mercury", result.Results[0].Name);
        Assert.Equal("Freddie Mercury", result.Results[1].Name);
        Assert.Equal("Mercury Rev", result.Results[2].Name);
        mediatorMock.Verify(m => m.Send(It.IsAny<IRequest<ArtistDto?>>(), It.IsAny<CancellationToken>()), Times.Never);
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

        var mediatorMock = new Mock<IMediator>();
        var handler = new SearchArtistsHandler(context, mediatorMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var page1 = await handler.Handle(new SearchArtistsQuery("queen", 1, 10), CancellationToken.None);
        var page2 = await handler.Handle(new SearchArtistsQuery("queen", 2, 10), CancellationToken.None);

        Assert.Equal(15, page1.TotalCount);
        Assert.Equal(10, page1.Results.Count);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(5, page2.Results.Count);
    }

    [Fact]
    public async Task Handle_FallsBackToMusicBrainzCrawl_WhenNoLocalMatches()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var provider = BuildProvider(dbName);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var crawledDto = new ArtistDto("crawled-mbid", "Brand New Artist", null, null, DateTime.UtcNow, new List<BandMembershipDto>());

        var mediatorMock = new Mock<IMediator>();
        mediatorMock
            .Setup(m => m.Send(It.Is<GetArtistQuery>(q => q.Name == "brand new"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(crawledDto);

        var handler = new SearchArtistsHandler(context, mediatorMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var result = await handler.Handle(new SearchArtistsQuery("brand new", 1, 10), CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("crawled-mbid", result.Results[0].MbId);
    }

    [Fact]
    public async Task Handle_ReturnsEmpty_WhenNoLocalMatchesAndCrawlFindsNothing()
    {
        var dbName = Guid.NewGuid().ToString();
        await using var provider = BuildProvider(dbName);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var mediatorMock = new Mock<IMediator>();
        mediatorMock
            .Setup(m => m.Send(It.IsAny<GetArtistQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ArtistDto?)null);

        var handler = new SearchArtistsHandler(context, mediatorMock.Object, NullLogger<SearchArtistsHandler>.Instance);

        var result = await handler.Handle(new SearchArtistsQuery("nobody", 1, 10), CancellationToken.None);

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Results);
    }
}
