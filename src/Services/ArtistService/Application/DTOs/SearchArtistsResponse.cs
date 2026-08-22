namespace MusicNetworkExplorer.ArtistService.Application.DTOs;

public record ArtistSearchResultDto(
    string MbId,
    string Name,
    DateOnly? BirthDate,
    string? ImageUrl,
    int? BandCount);

public record SearchArtistsResponse(
    IReadOnlyList<ArtistSearchResultDto> Results,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}
