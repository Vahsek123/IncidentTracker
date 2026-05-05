using IncidentTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace IncidentTracker.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
  public DbSet<Incident> Incidents => Set<Incident>();

  protected override void OnModelCreating(ModelBuilder b)
  {
    b.Entity<Incident>(e =>
    {
      e.Property(i => i.Category).HasConversion<string>();
      e.Property(i => i.Status).HasConversion<string>();
      e.Property(i => i.Title).HasMaxLength(200);
      e.Property(i => i.AssignedCrew).HasMaxLength(50);
    });
  }
}