using DTO.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public static readonly Guid ClassicalConfigurationId = new("5b0f3c1e-6a43-4d55-9a3e-2f7c0d1e9a01");

    public DbSet<AppUserEntity> AppUsers => Set<AppUserEntity>();
    public DbSet<ConfigurationEntity> Configurations => Set<ConfigurationEntity>();
    public DbSet<GameEntity> Games => Set<GameEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ConfigurationEntity>()
            .HasOne<AppUserEntity>()
            .WithMany()
            .HasForeignKey(c => c.OwnerUserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<GameEntity>()
            .HasOne<ConfigurationEntity>()
            .WithMany()
            .HasForeignKey(g => g.ConfigurationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Games stay as history when a player account is deleted.
        modelBuilder.Entity<GameEntity>()
            .HasOne<AppUserEntity>()
            .WithMany()
            .HasForeignKey(g => g.PlayerXUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<GameEntity>()
            .HasOne<AppUserEntity>()
            .WithMany()
            .HasForeignKey(g => g.PlayerOUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<GameEntity>().HasIndex(g => g.Status);

        modelBuilder.Entity<ConfigurationEntity>().HasData(new ConfigurationEntity
        {
            Id = ClassicalConfigurationId,
            Name = "Classical",
            OwnerUserId = null,
            BoardWidth = 5,
            BoardHeight = 5,
            GridSizeAndWinCondition = 3,
            GridStartPosX = 0,
            GridStartPosY = 0,
            GamePiecesPerPlayer = 4,
            RelocatePiecesAfterMoves = 4,
            ConcurrencyToken = "built-in-classical"
        });
    }
}
