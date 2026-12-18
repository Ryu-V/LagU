using Microsoft.EntityFrameworkCore;
using LagU.Models;

namespace LagU.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<AppUser> AppUser { get; set; }
        public DbSet<Stall> Stalls { get; set; }
        public DbSet<StallItem> StallItems { get; set; }
        public DbSet<StallLink> StallLinks { get; set; }
        public DbSet<StallLike> StallLikes { get; set; }
        public DbSet<StallComment> StallComments { get; set; }
        public DbSet<StallMessage> StallMessages { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AppUser>().ToTable("AppUser");

            // Prevent EF Core from failing on computed properties
            modelBuilder.Entity<AppUser>().Ignore(s => s.FirstName);
            modelBuilder.Entity<AppUser>().Ignore(s => s.Initials);

            modelBuilder.Entity<Stall>().Ignore(s => s.Location);
            modelBuilder.Entity<Stall>().Ignore(s => s.HoursText);
            modelBuilder.Entity<Stall>().Ignore(s => s.ClosesText);
            modelBuilder.Entity<Stall>().Ignore(s => s.StatusLine);
            modelBuilder.Entity<Stall>().Ignore(s => s.PublicStatus);
            modelBuilder.Entity<Stall>().Ignore(s => s.ItemsAvailable);
            modelBuilder.Entity<Stall>().Ignore(s => s.ItemsTotal);
            modelBuilder.Entity<Stall>().Ignore(s => s.LikesDelta);

            modelBuilder.Entity<StallLike>()
                .HasIndex(l => new { l.StallId, l.UserId })
                .IsUnique();
            modelBuilder.Entity<PasswordResetToken>()
                .HasIndex(t => t.TokenHash)
                .IsUnique();
        }
    }
}