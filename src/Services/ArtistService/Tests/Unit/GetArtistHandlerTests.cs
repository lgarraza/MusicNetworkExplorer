using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Moq;
using MusicNetworkExplorer.ArtistService.Application.Handlers;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Application.Services;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Tests.Unit;

public class GetArtistHandlerTests
{
    private static ServiceProvider BuildProvider(string dbName, IImageServiceClient imageServiceClient)
    {
        var services = new ServiceCollection();
        services.AddDbContext<ArtistContext>(options => options.UseInMemoryDatabase(dbName));
        services.AddSingleton(imageServiceClient);
        return services.BuildServiceProvider();
    }

    private static GetArtistHandler CreateHandler(
        ArtistContext context,
        IMusicBrainzClient musicBrainzClient,
        IServiceScopeFactory scopeFactory)
    {
        var cache = new ArtistCacheService(context, scopeFactory, NullLogger<ArtistCacheService>.Instance);
        return new GetArtistHandler(cache, musicBrainzClient, NullLogger<GetArtistHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ReturnsCachedArtist_WhenDataIsFresh()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        context.Artists.Add(new Artist
        {
            MbId = "artist-1",
            Name = "Freddie Mercury",
            FetchedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistQuery("Freddie Mercury"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("artist-1", result!.MbId);
        musicBrainzMock.Verify(c => c.GetArtistAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_CrawlsMusicBrainz_WhenNoLocalDataExists()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        imageClientMock
            .Setup(c => c.GetArtistImageUrlAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var crawlResult = new MusicBrainzCrawlResult(
            new MusicBrainzArtistDetail
            {
                Id = "artist-2",
                Name = "David Bowie",
                LifeSpan = new MusicBrainzLifeSpan { Begin = "1947-01-08" }
            },
            new List<MusicBrainzRelation>
            {
                new()
                {
                    Type = "member of band",
                    Begin = "1969",
                    Ended = false,
                    Artist = new MusicBrainzRelatedArtist { Id = "band-1", Name = "Tin Machine" }
                }
            });

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistAsync("David Bowie", It.IsAny<CancellationToken>()))
            .ReturnsAsync(crawlResult);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistQuery("David Bowie"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("artist-2", result!.MbId);
        Assert.Equal(new DateOnly(1947, 1, 8), result.BirthDate);
        Assert.Single(result.Bands);
        Assert.Equal("Tin Machine", result.Bands[0].Name);

        var persisted = await context.Artists
            .Include(a => a.Memberships)
            .FirstOrDefaultAsync(a => a.MbId == "artist-2");
        Assert.NotNull(persisted);
        Assert.Single(persisted!.Memberships);
    }

    [Fact]
    public async Task Handle_HandlesDuplicateBandRelations_WhenSameBandAppearsTwiceInCrawl()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        imageClientMock
            .Setup(c => c.GetArtistImageUrlAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var crawlResult = new MusicBrainzCrawlResult(
            new MusicBrainzArtistDetail { Id = "artist-6", Name = "John Lennon" },
            new List<MusicBrainzRelation>
            {
                new()
                {
                    Type = "member of band",
                    Begin = "1957",
                    Artist = new MusicBrainzRelatedArtist { Id = "beatles-mbid", Name = "The Beatles" }
                },
                new()
                {
                    Type = "member of band",
                    Begin = "1957",
                    Artist = new MusicBrainzRelatedArtist { Id = "beatles-mbid", Name = "The Beatles" }
                }
            });

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistAsync("John Lennon", It.IsAny<CancellationToken>()))
            .ReturnsAsync(crawlResult);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistQuery("John Lennon"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Single(result!.Bands);
        Assert.Equal("The Beatles", result.Bands[0].Name);
    }

    [Fact]
    public async Task Handle_RemovesStaleMembership_WhenNotPresentInFreshCrawl()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        imageClientMock
            .Setup(c => c.GetArtistImageUrlAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        context.Artists.Add(new Artist { MbId = "artist-5", Name = "Some Artist", FetchedAt = DateTime.UtcNow.AddDays(-2) });
        context.Bands.Add(new Band { MbId = "old-band", Name = "Old Band" });
        context.Memberships.Add(new Membership { ArtistMbId = "artist-5", BandMbId = "old-band" });
        await context.SaveChangesAsync();

        var crawlResult = new MusicBrainzCrawlResult(
            new MusicBrainzArtistDetail { Id = "artist-5", Name = "Some Artist" },
            new List<MusicBrainzRelation>());

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistAsync("Some Artist", It.IsAny<CancellationToken>()))
            .ReturnsAsync(crawlResult);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistQuery("Some Artist"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result!.Bands);

        var remainingMemberships = await context.Memberships.Where(m => m.ArtistMbId == "artist-5").ToListAsync();
        Assert.Empty(remainingMemberships);
    }

    [Fact]
    public async Task Handle_ReturnsStaleCache_WhenCrawlFails()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        context.Artists.Add(new Artist
        {
            MbId = "artist-3",
            Name = "Prince",
            FetchedAt = DateTime.UtcNow.AddDays(-2)
        });
        await context.SaveChangesAsync();

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MusicBrainzCrawlResult?)null);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistQuery("Prince"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("artist-3", result!.MbId);
    }

    [Fact]
    public async Task Handle_ReturnsNull_WhenArtistNotFoundAnywhere()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MusicBrainzCrawlResult?)null);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistQuery("Nobody"), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_ForcesCrawl_WhenFreshFlagIsSetEvenIfCacheIsFresh()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        imageClientMock
            .Setup(c => c.GetArtistImageUrlAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        context.Artists.Add(new Artist
        {
            MbId = "artist-4",
            Name = "Beatles",
            FetchedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var crawlResult = new MusicBrainzCrawlResult(
            new MusicBrainzArtistDetail { Id = "artist-4", Name = "Beatles" },
            new List<MusicBrainzRelation>());

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistAsync("Beatles", It.IsAny<CancellationToken>()))
            .ReturnsAsync(crawlResult);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistQuery("Beatles", ForceFresh: true), CancellationToken.None);

        Assert.NotNull(result);
        musicBrainzMock.Verify(c => c.GetArtistAsync("Beatles", It.IsAny<CancellationToken>()), Times.Once);
    }
}
