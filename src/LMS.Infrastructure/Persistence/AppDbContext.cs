using LMS.Domain.Entities;
using LMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole, string>(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Tutor> Tutors => Set<Tutor>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Student>(e =>
        {
            e.ToTable("Students"); e.HasKey(x => x.Id);
            e.Property(x => x.IdentityUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.IdentityUserId).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.IdentityUserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<Tutor>(e =>
        {
            e.ToTable("Tutors"); e.HasKey(x => x.Id);
            e.Property(x => x.IdentityUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.IdentityUserId).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.IdentityUserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<RefreshToken>(e =>
        {
            e.ToTable("RefreshTokens"); e.HasKey(x => x.Id);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.TokenHash).IsUnique(); e.HasIndex(x => new { x.UserId, x.ExpiresUtc });
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<IdentityRole>().HasData(
        new IdentityRole
        {
            Id = "8f14e45f-ceea-4d1d-a91d-000000000001",
            Name = "Student",
            NormalizedName = "STUDENT",
        },
        new IdentityRole
        {
            Id = "8f14e45f-ceea-4d1d-a91d-000000000002",
            Name = "Tutor",
            NormalizedName = "TUTOR",
        });
    }
}
