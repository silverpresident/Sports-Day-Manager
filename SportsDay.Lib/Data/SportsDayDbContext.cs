using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SportsDay.Lib.Models;

namespace SportsDay.Lib.Data;

public class SportsDayDbContext : IdentityDbContext
{
    public SportsDayDbContext(DbContextOptions<SportsDayDbContext> options)
        : base(options)
    {
    }

    public DbSet<Tournament> Tournaments { get; set; } = null!;
    public DbSet<House> Houses { get; set; } = null!;

    public DbSet<HouseLeader> HouseLeaders { get; set; } = null!;
    public DbSet<Event> Events { get; set; } = null!;
    public DbSet<EventTemplate> EventTemplates { get; set; } = null!;
    public DbSet<EventClassGroup> EventClassGroups { get; set; } = null!;
    public DbSet<Participant> Participants { get; set; } = null!;
    public DbSet<Result> Results { get; set; } = null!;
    public DbSet<Announcement> Announcements { get; set; } = null!;
    public DbSet<EventUpdate> EventUpdates { get; set; } = null!;
    public DbSet<HouseMessage> HouseMessages { get; set; } = null!;
    public DbSet<TournamentHouseSummary> TournamentHouseSummaries { get; set; } = null!;
    public DbSet<OAuthClient> OAuthClients { get; set; } = null!;
    public DbSet<OAuthAuthorizationCode> OAuthAuthorizationCodes { get; set; } = null!;
    public DbSet<OAuthConsent> OAuthConsents { get; set; } = null!;
    public DbSet<OAuthRefreshToken> OAuthRefreshTokens { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Tournament relationships
        modelBuilder.Entity<Tournament>()
            .HasMany(t => t.Events)
            .WithOne(e => e.Tournament)
            .HasForeignKey(e => e.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tournament>()
            .HasMany(t => t.Participants)
            .WithOne(p => p.Tournament)
            .HasForeignKey(p => p.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tournament>()
            .HasMany(t => t.Results)
            .WithOne(r => r.Tournament)
            .HasForeignKey(r => r.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tournament>()
            .HasMany(t => t.Announcements)
            .WithOne(a => a.Tournament)
            .HasForeignKey(a => a.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tournament>()
            .HasMany(t => t.Updates)
            .WithOne(u => u.Tournament)
            .HasForeignKey(u => u.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tournament>()
            .HasMany(t => t.HouseSummaries)
            .WithOne(s => s.Tournament)
            .HasForeignKey(s => s.TournamentId)
            .OnDelete(DeleteBehavior.Cascade);

        // House relationships
        modelBuilder.Entity<House>()
            .HasMany(h => h.Participants)
            .WithOne(p => p.House)
            .HasForeignKey(p => p.HouseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<House>()
            .HasMany(h => h.Results)
            .WithOne(r => r.House)
            .HasForeignKey(r => r.HouseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<House>()
            .HasMany(h => h.TournamentSummaries)
            .WithOne(s => s.House)
            .HasForeignKey(s => s.HouseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<House>()
            .HasMany(h => h.HouseLeaders)
            .WithOne(hl => hl.House)
            .HasForeignKey(hl => hl.HouseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<House>()
            .HasMany(h => h.Messages)
            .WithOne(m => m.House)
            .HasForeignKey(m => m.HouseId)
            .OnDelete(DeleteBehavior.Cascade);

        // Event relationships
        modelBuilder.Entity<Event>()
            .HasMany(e => e.Results)
            .WithOne(r => r.Event)
            .HasForeignKey(r => r.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Event>()
            .HasMany(e => e.Updates)
            .WithOne(u => u.Event)
            .HasForeignKey(u => u.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // Participant relationships
        modelBuilder.Entity<Participant>()
            .HasMany(p => p.Results)
            .WithOne(r => r.Participant)
            .HasForeignKey(r => r.ParticipantId)
            .OnDelete(DeleteBehavior.Cascade);

            
        // Configure enums as strings
        modelBuilder.Entity<Announcement>()
            .Property(r => r.Priority)
            .HasConversion<string>();
        modelBuilder.Entity<Participant>()
            .Property(r => r.GenderGroup)
            .HasConversion<string>();

        // Event enum conversions
        modelBuilder.Entity<Event>()
            .Property(r => r.GenderGroup)
            .HasConversion<string>();
        modelBuilder.Entity<Event>()
            .Property(r => r.Status)
            .HasConversion<string>();
        modelBuilder.Entity<Event>()
            .Property(e => e.Type)
            .HasConversion<string>();
        modelBuilder.Entity<Event>()
            .Property(e => e.Record)
            .HasColumnType("decimal(18,4)");

        // EventTemplate enum conversions
        modelBuilder.Entity<EventTemplate>()
            .Property(et => et.GenderGroup)
            .HasConversion<string>();
        modelBuilder.Entity<EventTemplate>()
            .Property(et => et.Type)
            .HasConversion<string>();
        modelBuilder.Entity<EventTemplate>()
            .Property(et => et.Record)
            .HasColumnType("decimal(18,4)");

        modelBuilder.Entity<Result>()
            .Property(r => r.SpeedOrDistance)
            .HasColumnType("decimal(18,4)");

        modelBuilder.Entity<HouseMessage>()
            .HasIndex(m => new { m.HouseId, m.IsDeleted, m.IsRead });

        modelBuilder.Entity<OAuthClient>()
            .HasIndex(client => client.ClientId)
            .IsUnique();

        modelBuilder.Entity<OAuthAuthorizationCode>()
            .HasIndex(code => code.CodeHash)
            .IsUnique();

        modelBuilder.Entity<OAuthAuthorizationCode>()
            .HasIndex(code => code.ExpiresAt);

        modelBuilder.Entity<OAuthConsent>()
            .HasIndex(consent => new { consent.UserId, consent.ClientId, consent.DecidedAt });

        modelBuilder.Entity<OAuthRefreshToken>()
            .HasIndex(token => token.TokenHash)
            .IsUnique();

        modelBuilder.Entity<OAuthRefreshToken>()
            .HasIndex(token => token.ExpiresAt);

        // Indexes for Query Performance
        modelBuilder.Entity<Participant>()
            .HasIndex(p => new { p.TournamentId, p.HouseId });

        modelBuilder.Entity<Participant>()
            .HasIndex(p => new { p.TournamentId, p.ParticipantNumber })
            .IsUnique();

        modelBuilder.Entity<Event>()
            .HasIndex(e => new { e.TournamentId, e.EventNumber });

        modelBuilder.Entity<Result>()
            .HasIndex(r => new { r.EventId, r.ParticipantId });
    }
}
