using Data.Models;
using Microsoft.EntityFrameworkCore;
namespace Data
{
    public class DbContextAPI : DbContext
    {
        public DbSet<Team> Teams { get; set; }
        public DbSet<MatchResult> MatchResults { get; set; }
        public DbSet<Player> Players { get; set; }
        public DbContextAPI(DbContextOptions<DbContextAPI> options) : base(options) { }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Team>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.Property(e => e.IsDeleted).IsRequired();
                entity.HasQueryFilter(e => !e.IsDeleted);
            });

            modelBuilder.Entity<MatchResult>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TeamOneId).IsRequired();
                entity.Property(e => e.TeamTwoId).IsRequired();
                entity.Property(e => e.TeamOneScore).IsRequired();
                entity.Property(e => e.TeamTwoScore).IsRequired();
                entity.Property(e => e.PlayedAt).IsRequired();
                entity.HasOne<Team>()
                    .WithMany()
                    .HasForeignKey(e => e.TeamOneId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Team>()
                    .WithMany()
                    .HasForeignKey(e => e.TeamTwoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Player>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Nickname).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Age).IsRequired();
                entity.HasOne<Team>()
                    .WithMany()
                    .HasForeignKey(e => e.TeamId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
