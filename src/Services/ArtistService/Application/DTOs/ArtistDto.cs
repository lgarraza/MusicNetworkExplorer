namespace MusicNetworkExplorer.ArtistService.Application.DTOs;

public record ArtistDto(
    string MbId,
    string Name,
    DateOnly? BirthDate,
    string? ImageUrl,
    DateTime FetchedAt,
    IReadOnlyList<BandMembershipDto> Bands);

public record BandMembershipDto(
    string MbId,
    string Name,
    DateOnly? Founded,
    DateOnly? Dissolved,
    string? ImageUrl,
    DateOnly? JoinDate,
    DateOnly? LeaveDate);
