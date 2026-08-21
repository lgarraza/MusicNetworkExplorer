using Microsoft.EntityFrameworkCore;
using MusicNetworkExplorer.ArtistService.Domain;

namespace MusicNetworkExplorer.ArtistService.Infrastructure;

public class ArtistContext : DbContext
{
    public ArtistContext(DbContextOptions<ArtistContext> options) : base(options)
    {
    }

    public DbSet<Artist> Artists => Set<Artist>();
    public DbSet<Band> Bands => Set<Band>();
    public DbSet<Membership> Memberships => Set<Membership>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Artist>(entity =>
        {
            entity.HasKey(a => a.MbId);
            entity.Property(a => a.Name).IsRequired();
            entity.HasIndex(a => a.Name);
        });

        modelBuilder.Entity<Band>(entity =>
        {
            entity.HasKey(b => b.MbId);
            entity.Property(b => b.Name).IsRequired();
        });

        modelBuilder.Entity<Membership>(entity =>
        {
            entity.HasKey(m => new { m.ArtistMbId, m.BandMbId });

            entity.HasOne(m => m.Artist)
                .WithMany(a => a.Memberships)
                .HasForeignKey(m => m.ArtistMbId);

            entity.HasOne(m => m.Band)
                .WithMany(b => b.Memberships)
                .HasForeignKey(m => m.BandMbId);
        });
    }
}
