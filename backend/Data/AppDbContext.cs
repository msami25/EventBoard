using EventBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBoard.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Event> Events { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<EventRsvp> EventRsvps { get; set; }
    public DbSet<EventFavorite> EventFavorites { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<RevokedAccessToken> RevokedAccessTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ───────────────────────── Category ─────────────────────────
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name)
                  .IsRequired()
                  .HasMaxLength(100);
        });

        // ───────────────────────── User ─────────────────────────────
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.UserName)
                  .IsRequired()
                  .HasMaxLength(100);
            entity.Property(u => u.Email)
                  .IsRequired()
                  .HasMaxLength(256);
            entity.Property(u => u.PasswordHash)
                  .IsRequired()
                  .HasMaxLength(255);
            entity.Property(u => u.Role)
                  .IsRequired()
                  .HasMaxLength(50);
            entity.Property(u => u.IsDisabled)
                  .HasDefaultValue(false);
            entity.Property(u => u.AuthenticationVersion)
                  .HasDefaultValue(0);
        });

        // ───────────────────────── Event ────────────────────────────
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title)
                  .IsRequired()
                  .HasMaxLength(200);
            entity.Property(e => e.Description)
                  .HasMaxLength(1000);
            entity.Property(e => e.Date)
                  .IsRequired();
            entity.Property(e => e.Location)
                  .HasMaxLength(200);

            // FK → Category (Restrict to prevent circular cascade paths)
            entity.HasOne(e => e.Category)
                  .WithMany(c => c.Events)
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            // FK → User (Organizer)
            entity.HasOne(e => e.Organizer)
                  .WithMany(u => u.OrganizedEvents)
                  .HasForeignKey(e => e.OrganizerId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Phase-1 Indexes
            entity.HasIndex(e => e.Date);
            entity.HasIndex(e => e.CategoryId);
        });

        // ───────────────────────── EventRsvp ────────────────────────
        modelBuilder.Entity<EventRsvp>(entity =>
        {
            entity.ToTable("EventRsvps");
            entity.HasKey(rsvp => rsvp.Id);
            entity.Property(rsvp => rsvp.RespondedAt)
                  .IsRequired();

            entity.Property(rsvp => rsvp.Response)
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();

            entity.HasOne(rsvp => rsvp.Event)
                  .WithMany(@event => @event.EventRsvps)
                  .HasForeignKey(rsvp => rsvp.EventId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rsvp => rsvp.User)
                  .WithMany(user => user.EventRsvps)
                  .HasForeignKey(rsvp => rsvp.UserId)
                  .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(rsvp => rsvp.Response);
            entity.HasIndex(rsvp => new { rsvp.EventId, rsvp.UserId })
                  .IsUnique();
        });

        // ───────────────────────── EventFavorite (explicit join table) ──
        modelBuilder.Entity<EventFavorite>(entity =>
        {
            // Composite primary key
            entity.HasKey(ef => new { ef.UserId, ef.EventId });

            entity.Property(ef => ef.AddedAt)
                  .IsRequired();

            // FK → User (Cascade)
            entity.HasOne(ef => ef.User)
                  .WithMany(u => u.EventFavorites)
                  .HasForeignKey(ef => ef.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            // FK → Event (NoAction to prevent multiple cascade paths)
            entity.HasOne(ef => ef.Event)
                  .WithMany(e => e.EventFavorites)
                  .HasForeignKey(ef => ef.EventId)
                  .OnDelete(DeleteBehavior.NoAction);
        });

        // ───────────────────────── RefreshToken ─────────────────────
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasOne(rt => rt.User)
                  .WithMany()
                  .HasForeignKey(rt => rt.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RevokedAccessToken>(entity =>
        {
            entity.HasKey(token => token.Id);
            entity.Property(token => token.JwtId)
                  .IsRequired()
                  .HasMaxLength(128);
            entity.HasIndex(token => token.JwtId)
                  .IsUnique();
            entity.HasIndex(token => token.ExpiresAt);
        });
    }
}
