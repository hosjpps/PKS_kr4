using Microsoft.EntityFrameworkCore;
using TouristGuide.Models;

namespace TouristGuide.Data;

public class TourismDbContext : DbContext
{
    public TourismDbContext(DbContextOptions<TourismDbContext> options) : base(options) { }

    public DbSet<City> Cities => Set<City>();
    public DbSet<Attraction> Attractions => Set<Attraction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<City>()
            .HasMany(c => c.Attractions)
            .WithOne(a => a.City!)
            .HasForeignKey(a => a.CityId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<City>().HasIndex(c => c.Name);
    }
}
