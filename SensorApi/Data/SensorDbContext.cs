using Microsoft.EntityFrameworkCore;
using SensorApi.Models;

namespace SensorApi.Data
{
    public class SensorDbContext : DbContext
    {
        public SensorDbContext(DbContextOptions<SensorDbContext> options) : base(options)
        {
        }

        public DbSet<SensorReading> Readings => Set<SensorReading>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SensorReading>()
                .HasIndex(r => r.Timestamp);

            modelBuilder.Entity<SensorReading>()
                .HasIndex(r => r.SensorId);
        }
    }
}


