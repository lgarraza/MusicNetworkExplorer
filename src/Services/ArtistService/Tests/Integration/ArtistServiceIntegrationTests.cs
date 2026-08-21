using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Domain;
using MusicNetworkExplorer.ArtistService.Infrastructure;

namespace MusicNetworkExplorer.ArtistService.Tests.Integration;

public class ArtistServiceIntegrationTests : IClassFixture<ArtistServiceIntegrationTests.TestFactory>
{
    private readonly TestFactory _factory;

    public ArtistServiceIntegrationTests(TestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetArtist_ReturnsSeededArtist_ByMbId()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();
            context.Artists.Add(new Artist
            {
                MbId = "seed-artist-1",
                Name = "Integration Artist",
                FetchedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/artists/seed-artist-1");

        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<ArtistDto>();

        Assert.NotNull(dto);
        Assert.Equal("seed-artist-1", dto!.MbId);
    }

    [Fact]
    public async Task GetArtist_ReturnsNotFound_WhenMbIdDoesNotExistAndCrawlFails()
    {
        _factory.MusicBrainzClientMock
            .Setup(c => c.GetArtistByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MusicBrainzCrawlResult?)null);

        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/artists/unknown-mbid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SearchArtist_ReturnsCachedArtist_ByName()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();
            context.Artists.Add(new Artist
            {
                MbId = "seed-artist-2",
                Name = "Searchable Artist",
                FetchedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/artists/search?name={Uri.EscapeDataString("Searchable Artist")}");

        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<ArtistDto>();

        Assert.NotNull(dto);
        Assert.Equal("seed-artist-2", dto!.MbId);
    }

    [Fact]
    public async Task SearchArtist_ReturnsNotFound_WhenNameDoesNotExistAndCrawlFails()
    {
        _factory.MusicBrainzClientMock
            .Setup(c => c.GetArtistAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MusicBrainzCrawlResult?)null);

        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/artists/search?name={Uri.EscapeDataString("Nobody Ever Heard Of")}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public class TestFactory : WebApplicationFactory<Program>
    {
        public string DbName { get; } = Guid.NewGuid().ToString();
        public Mock<IMusicBrainzClient> MusicBrainzClientMock { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ArtistContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ArtistContext>>();
                services.AddDbContext<ArtistContext>(options => options.UseInMemoryDatabase(DbName));

                services.RemoveAll<IMusicBrainzClient>();
                services.AddSingleton(MusicBrainzClientMock.Object);

                services.RemoveAll<IImageServiceClient>();
                var imageMock = new Mock<IImageServiceClient>();
                imageMock
                    .Setup(c => c.GetArtistImageUrlAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync((string?)null);
                services.AddSingleton(imageMock.Object);
            });
        }
    }
}
