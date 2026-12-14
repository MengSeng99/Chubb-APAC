using System.Text.Json;
using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Claims.Domain.Common;
using Claims.Domain.Events;
using Claims.Domain.Notifications;
using Claims.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Claims.Infrastructure.Persistence;

public sealed class ClaimsDbContext : DbContext, IApplicationDbContext
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(builder =>
        {
            builder.ToTable("Users");
            builder.HasKey(u => u.Id);
            builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
            builder.HasIndex(u => u.Email).IsUnique();
            builder.Property(u => u.FullName).HasMaxLength(200).IsRequired();
            builder.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(u => u.Market).HasConversion<string>().HasMaxLength(8);
            builder.Property(u => u.CreatedAtUtc).IsRequired();
        });

        modelBuilder.Entity<Claim>(builder =>
        {
            builder.ToTable("Claims");
            builder.HasKey(c => c.Id);
            builder.Property(c => c.ClaimNumber).HasMaxLength(32).IsRequired();
            builder.HasIndex(c => c.ClaimNumber).IsUnique();
            builder.Property(c => c.Market).HasConversion<string>().HasMaxLength(8).IsRequired();
            builder.Property(c => c.ClaimType).HasConversion<string>().HasMaxLength(16).IsRequired();
            builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(c => c.Description).HasMaxLength(2000).IsRequired();
            builder.Property(c => c.Location).HasMaxLength(200).IsRequired();
            builder.Property(c => c.EstimatedLoss).HasPrecision(18, 2);
            builder.Property(c => c.ApprovedAmount).HasPrecision(18, 2);
            builder.Property(c => c.SettlementAmount).HasPrecision(18, 2);
            builder.Property(c => c.CreatedAtUtc).IsRequired();
            builder.Property(c => c.UpdatedAtUtc).IsRequired();

            // SQL Server rowversion. SQLite (used by tests) has no rowversion, so it is a plain concurrency token there.
            if (Database.IsSqlServer())
            {
                builder.Property(c => c.RowVersion).IsRowVersion();
            }
            else
            {
                builder.Property(c => c.RowVersion).IsConcurrencyToken();
            }

            builder.HasIndex(c => new { c.Market, c.Status });
            builder.HasIndex(c => c.ClaimantId);
            builder.HasIndex(c => c.AssignedOfficerId);
            builder.HasIndex(c => c.CreatedAtUtc);

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.ClaimantId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.AssignedOfficerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(c => c.StatusHistory)
                .WithOne()
                .HasForeignKey(h => h.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Documents)
                .WithOne()
                .HasForeignKey(d => d.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Assignments)
                .WithOne()
                .HasForeignKey(a => a.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Assessments)
                .WithOne()
                .HasForeignKey(a => a.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.Decisions)
                .WithOne()
                .HasForeignKey(d => d.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(c => c.InformationRequests)
                .WithOne()
                .HasForeignKey(r => r.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(c => c.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(c => c.Documents).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(c => c.Assignments).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(c => c.Assessments).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(c => c.Decisions).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(c => c.InformationRequests).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ClaimStatusHistory>(builder =>
        {
            builder.ToTable("ClaimStatusHistory");
            builder.HasKey(h => h.Id);
            builder.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(32);
            builder.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(h => h.Remarks).HasMaxLength(1000);
            builder.HasIndex(h => new { h.ClaimId, h.ChangedAtUtc });
        });

        modelBuilder.Entity<ClaimAssignment>(builder =>
        {
            builder.ToTable("ClaimAssignments");
            builder.HasKey(a => a.Id);
            builder.Ignore(a => a.IsActive);
            builder.HasIndex(a => new { a.ClaimId, a.OfficerId });
            builder.HasIndex(a => a.OfficerId);
        });

        modelBuilder.Entity<ClaimAssessment>(builder =>
        {
            builder.ToTable("ClaimAssessments");
            builder.HasKey(a => a.Id);
            builder.Property(a => a.DamageDescription).HasMaxLength(4000).IsRequired();
            builder.Property(a => a.AssessedAmount).HasPrecision(18, 2);
            builder.Property(a => a.Recommendation).HasConversion<string>().HasMaxLength(16).IsRequired();
            builder.Property(a => a.Remarks).HasMaxLength(2000);
            builder.HasIndex(a => a.ClaimId);
        });

        modelBuilder.Entity<ClaimDecision>(builder =>
        {
            builder.ToTable("ClaimDecisions");
            builder.HasKey(d => d.Id);
            builder.Property(d => d.DecisionType).HasConversion<string>().HasMaxLength(16).IsRequired();
            builder.Property(d => d.ApprovedAmount).HasPrecision(18, 2);
            builder.Property(d => d.Remarks).HasMaxLength(2000).IsRequired();
            builder.HasIndex(d => d.ClaimId);
        });

        modelBuilder.Entity<ClaimDocument>(builder =>
        {
            builder.ToTable("ClaimDocuments");
            builder.HasKey(d => d.Id);
            builder.Property(d => d.FileName).HasMaxLength(260).IsRequired();
            builder.Property(d => d.StoragePath).HasMaxLength(500).IsRequired();
            builder.Property(d => d.ContentType).HasMaxLength(100).IsRequired();
            builder.HasIndex(d => d.ClaimId);
        });

        modelBuilder.Entity<InformationRequest>(builder =>
        {
            builder.ToTable("InformationRequests");
            builder.HasKey(r => r.Id);
            builder.Property(r => r.Question).HasMaxLength(1000).IsRequired();
            builder.Property(r => r.Response).HasMaxLength(4000);
            builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
            builder.HasIndex(r => r.ClaimId);
        });

        modelBuilder.Entity<OutboxEvent>(builder =>
        {
            builder.ToTable("OutboxEvents");
            builder.HasKey(e => e.Id);
            builder.Property(e => e.Type).HasMaxLength(200).IsRequired();
            builder.Property(e => e.PayloadJson).IsRequired();
            builder.Property(e => e.LastError).HasMaxLength(1000);
            builder.HasIndex(e => new { e.ProcessedAtUtc, e.OccurredAtUtc });
        });

        modelBuilder.Entity<Notification>(builder =>
        {
            builder.ToTable("Notifications");
            builder.HasKey(n => n.Id);
            builder.Property(n => n.Title).HasMaxLength(200).IsRequired();
            builder.Property(n => n.Message).HasMaxLength(1000).IsRequired();
            builder.HasIndex(n => new { n.UserId, n.CreatedAtUtc });
        });

        // All primary keys are generated by the domain (Guid.NewGuid). EF must know they are
        // never database-generated, otherwise new child rows added to a tracked aggregate are
        // treated as updates instead of inserts.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var id = entityType.FindProperty("Id");
            if (id is not null && id.ClrType == typeof(Guid))
            {
                id.ValueGenerated = ValueGenerated.Never;
            }
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AddOutboxEvents();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void AddOutboxEvents()
    {
        var aggregates = ChangeTracker.Entries<Entity>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();

        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                var type = domainEvent.GetType().Name;
                var claimId = TryGetClaimId(domainEvent);

                OutboxEvents.Add(OutboxEvent.Create(
                    type,
                    claimId,
                    JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), SerializerOptions),
                    DateTime.SpecifyKind(domainEvent.OccurredAtUtc, DateTimeKind.Utc)));
            }

            aggregate.ClearDomainEvents();
        }
    }

    private static Guid? TryGetClaimId(IDomainEvent domainEvent) => domainEvent switch
    {
        ClaimSubmittedDomainEvent e => e.ClaimId,
        ClaimAssignedDomainEvent e => e.ClaimId,
        ClaimStatusChangedDomainEvent e => e.ClaimId,
        InformationRequestedDomainEvent e => e.ClaimId,
        InformationProvidedDomainEvent e => e.ClaimId,
        ClaimDecisionRecordedDomainEvent e => e.ClaimId,
        ClaimSettledDomainEvent e => e.ClaimId,
        _ => null
    };
}
