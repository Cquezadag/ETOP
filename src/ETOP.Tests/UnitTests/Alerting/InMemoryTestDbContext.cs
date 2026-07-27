using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Incidents.Entities;
using ETOP.Domain.Incidents.Enums;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Tests.UnitTests.Alerting;

public class InMemoryTestDbContext : IApplicationDbContext, IDisposable
{
    private readonly DbContext _context;

    public InMemoryTestDbContext(DbContext context)
    {
        _context = context;
    }

    public DbSet<T> Set<T>() where T : class => _context.Set<T>();

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

    public void Dispose() => _context.Dispose();
}

public class TestIncidentDbContext : DbContext
{
    public DbSet<Incident> Incidents => Set<Incident>();

    public TestIncidentDbContext(DbContextOptions<TestIncidentDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Incident>().HasKey(i => i.Id);
        modelBuilder.Entity<Incident>().Property(i => i.TenantId);
        modelBuilder.Entity<Incident>().Property(i => i.DeviceId);
        modelBuilder.Entity<Incident>().Property(i => i.Title).HasMaxLength(500);
        modelBuilder.Entity<Incident>().Property(i => i.Description).HasMaxLength(2000);
        modelBuilder.Entity<Incident>().Property(i => i.Severity).HasMaxLength(50);
        modelBuilder.Entity<Incident>().Property(i => i.RuleId).HasMaxLength(100);
        modelBuilder.Entity<Incident>().Property(i => i.Resolution).HasMaxLength(2000);
        modelBuilder.Entity<Incident>().Property(i => i.Status);
        modelBuilder.Entity<Incident>().Ignore(i => i.DomainEvents);
    }
}
