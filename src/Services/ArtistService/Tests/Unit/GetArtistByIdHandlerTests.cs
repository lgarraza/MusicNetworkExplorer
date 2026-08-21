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

public class GetArtistByIdHandlerTests
{
    private static ServiceProvider BuildProvider(string dbName, IImageServiceClient imageServiceClient)
    {
        var services = new ServiceCollection();
        services.AddDbContext<ArtistContext>(options => options.UseInMemoryDatabase(dbName));
        services.AddSingleton(imageServiceClient);
        return services.BuildServiceProvider();
    }

    private static GetArtistByIdHandler CreateHandler(
        ArtistContext context,
        IMusicBrainzClient musicBrainzClient,
        IServiceScopeFactory scopeFactory)
    {
        var cache = new ArtistCacheService(context, scopeFactory, NullLogger<ArtistCacheService>.Instance);
        return new GetArtistByIdHandler(cache, musicBrainzClient, NullLogger<GetArtistByIdHandler>.Instance);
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
            MbId = "022589ac-artist",
            Name = "Freddie Mercury",
            FetchedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistByIdQuery("022589ac-artist"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("022589ac-artist", result!.MbId);
        musicBrainzMock.Verify(c => c.GetArtistByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_CrawlsMusicBrainzById_WhenNoLocalDataExists()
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
            new MusicBrainzArtistDetail { Id = "bowie-mbid", Name = "David Bowie" },
            new List<MusicBrainzRelation>
            {
                new()
                {
                    Type = "member of band",
                    Begin = "1969",
                    Artist = new MusicBrainzRelatedArtist { Id = "band-1", Name = "Tin Machine" }
                }
            });

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistByIdAsync("bowie-mbid", It.IsAny<CancellationToken>()))
            .ReturnsAsync(crawlResult);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistByIdQuery("bowie-mbid"), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("bowie-mbid", result!.MbId);
        Assert.Single(result.Bands);
        musicBrainzMock.Verify(c => c.GetArtistAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ReturnsNull_WhenMbIdNotFoundAnywhere()
    {
        var dbName = Guid.NewGuid().ToString();
        var imageClientMock = new Mock<IImageServiceClient>();
        await using var provider = BuildProvider(dbName, imageClientMock.Object);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

        var musicBrainzMock = new Mock<IMusicBrainzClient>();
        musicBrainzMock
            .Setup(c => c.GetArtistByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MusicBrainzCrawlResult?)null);

        var handler = CreateHandler(context, musicBrainzMock.Object, provider.GetRequiredService<IServiceScopeFactory>());

        var result = await handler.Handle(new GetArtistByIdQuery("nonexistent-mbid"), CancellationToken.None);

        Assert.Null(result);
    }
}
