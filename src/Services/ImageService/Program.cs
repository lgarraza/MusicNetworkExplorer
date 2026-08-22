using MusicNetworkExplorer.ImageService.Application.Handlers;
using MusicNetworkExplorer.ImageService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(GetArtistImageHandler).Assembly));

builder.Services.AddHttpClient("MusicBrainz", client =>
{
    var baseUrl = builder.Configuration["MusicBrainz:BaseUrl"] ?? "https://musicbrainz.org/ws/2/";
    var userAgent = builder.Configuration["MusicBrainz:UserAgent"] ?? "MusicNetworkExplorer/1.0";

    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddHttpClient("ExternalMetadata", client =>
{
    var userAgent = builder.Configuration["MusicBrainz:UserAgent"] ?? "MusicNetworkExplorer/1.0";
    client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    client.Timeout = TimeSpan.FromSeconds(8);
});

builder.Services.AddScoped<IMusicBrainzImageExtractor, MusicBrainzImageExtractor>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program
{
}
