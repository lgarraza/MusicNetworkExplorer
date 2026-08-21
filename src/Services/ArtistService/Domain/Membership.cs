namespace MusicNetworkExplorer.ArtistService.Domain;

public class Membership
{
    public string ArtistMbId { get; set; } = string.Empty;
    public string BandMbId { get; set; } = string.Empty;

    public DateOnly? JoinDate { get; set; }
    public DateOnly? LeaveDate { get; set; }

    public Artist Artist { get; set; } = null!;
    public Band Band { get; set; } = null!;
}
