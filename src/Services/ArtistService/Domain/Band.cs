namespace MusicNetworkExplorer.ArtistService.Domain;

public class Band
{
    public string MbId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateOnly? Founded { get; set; }
    public DateOnly? Dissolved { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime FetchedAt { get; set; }

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
}
