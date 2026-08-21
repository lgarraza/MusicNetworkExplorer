using System.Diagnostics;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MusicNetworkExplorer.ArtistService.Application.DTOs;
using MusicNetworkExplorer.ArtistService.Application.Queries;
using MusicNetworkExplorer.ArtistService.Extensions;
using MusicNetworkExplorer.ArtistService.Infrastructure;
using SeedMusicBrainzData;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

var configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:ArtistDb"] = Environment.GetEnvironmentVariable("ARTISTDB_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=musicnetwork;Username=postgres;Password=postgres;",
        ["MusicBrainz:BaseUrl"] = Environment.GetEnvironmentVariable("MUSICBRAINZ_BASEURL")
            ?? "https://musicbrainz.org/ws/2/",
        ["MusicBrainz:UserAgent"] = "MusicNetworkExplorer-Seed/1.0 ( https://github.com/musicnetworkexplorer )",
        ["ImageService:BaseUrl"] = Environment.GetEnvironmentVariable("IMAGESERVICE_BASEURL")
            ?? "http://localhost:5052/",
    })
    .Build();

var services = new ServiceCollection();
services.AddLogging(builder => builder.AddSerilog());
services.AddArtistServices(configuration);

await using var provider = services.BuildServiceProvider();

using (var migrationScope = provider.CreateScope())
{
    var context = migrationScope.ServiceProvider.GetRequiredService<ArtistContext>();
    await context.Database.MigrateAsync();
}

var artistNames = SeedArtistNames.All;
Log.Information("[Seed] Starting population from MusicBrainz... ({Count} artists)", artistNames.Count);

var stopwatch = Stopwatch.StartNew();
var processed = 0;
var skipped = 0;
var failed = 0;

foreach (var name in artistNames)
{
    using var scope = provider.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<ArtistContext>();

    var alreadyExists = await context.Artists.AnyAsync(a => a.Name.ToLower() == name.ToLower());
    if (alreadyExists)
    {
        Log.Information("[Seed] Skipping {Artist} (already in database)", name);
        skipped++;
        continue;
    }

    Log.Information("[Seed] Processing: {Artist}", name);

    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
    ArtistDto? result = null;

    for (var attempt = 1; attempt <= 2 && result is null; attempt++)
    {
        try
        {
            result = await mediator.Send(new GetArtistQuery(name));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "[Seed] Attempt {Attempt} failed for {Artist}", attempt, name);
        }
    }

    if (result is null)
    {
        Log.Warning("[Seed] {Artist} not found on MusicBrainz or crawl failed after retry, skipping", name);
        failed++;
        continue;
    }

    processed++;

    if (processed % 25 == 0)
    {
        Log.Information("[Seed] {Processed}/{Total} artists processed...", processed, artistNames.Count);
    }
}

stopwatch.Stop();

int artistCount, bandCount, membershipCount;
using (var summaryScope = provider.CreateScope())
{
    var context = summaryScope.ServiceProvider.GetRequiredService<ArtistContext>();
    artistCount = await context.Artists.CountAsync();
    bandCount = await context.Bands.CountAsync();
    membershipCount = await context.Memberships.CountAsync();
}

var elapsed = stopwatch.Elapsed;
Log.Information(
    "[Seed] Summary: {ArtistCount} artists, {BandCount} bands, {MembershipCount} memberships in database ({Processed} processed, {Skipped} skipped, {Failed} failed) in {Minutes}m {Seconds}s",
    artistCount, bandCount, membershipCount, processed, skipped, failed, elapsed.Minutes, elapsed.Seconds);

Log.CloseAndFlush();
