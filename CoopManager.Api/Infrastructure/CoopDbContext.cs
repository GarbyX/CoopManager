using CoopManager.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoopManager.Api.Infrastructure;

public sealed class CoopDbContext(DbContextOptions<CoopDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<MonthlyDue> MonthlyDues => Set<MonthlyDue>();
    public DbSet<DuesPayment> DuesPayments => Set<DuesPayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Member configuration
        modelBuilder.Entity<Member>(entity =>
        {
            entity.ToTable("members");
            entity.HasKey(m => m.Id);

            entity.Property(m => m.MembershipNumber).HasMaxLength(32).IsRequired();
            entity.Property(m => m.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(m => m.LastName).HasMaxLength(100).IsRequired();
            entity.Property(m => m.Email).HasMaxLength(256).IsRequired();
            entity.Property(m => m.PhoneNumber).HasMaxLength(32).IsRequired();
            entity.Property(m => m.PasswordHash).HasMaxLength(512).IsRequired();
            entity.Property(m => m.TotalContributions).HasPrecision(18, 2);

            entity.HasIndex(m => m.Email).IsUnique();
            entity.HasIndex(m => m.MembershipNumber).IsUnique();
        });

        // MonthlyDue configuration
        modelBuilder.Entity<MonthlyDue>(entity =>
        {
            entity.ToTable("monthly_dues");
            entity.HasKey(d => d.Id);

            entity.Property(d => d.BillingPeriod).HasMaxLength(7).IsRequired(); // YYYY-MM
            entity.Property(d => d.AmountDue).HasPrecision(18, 2);
            entity.Property(d => d.AmountPaid).HasPrecision(18, 2);

            // PostgreSQL xmin system column for optimistic concurrency
            entity.Property(d => d.RowVersion)
                  .HasColumnName("xmin")
                  .HasColumnType("xid")
                  .ValueGeneratedOnAddOrUpdate()
                  .IsConcurrencyToken();

            // Prevent duplicate due schedules for the same member & month
            entity.HasIndex(d => new { d.MemberId, d.BillingPeriod }).IsUnique();
            entity.HasIndex(d => d.Status);

            entity.HasOne(d => d.Member)
                  .WithMany(m => m.MonthlyDues)
                  .HasForeignKey(d => d.MemberId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // DuesPayment configuration
        modelBuilder.Entity<DuesPayment>(entity =>
        {
            entity.ToTable("dues_payments");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.PaymentReference).HasMaxLength(64).IsRequired();
            entity.Property(p => p.Amount).HasPrecision(18, 2);
            entity.Property(p => p.Notes).HasMaxLength(500);

            entity.HasIndex(p => p.PaymentReference).IsUnique();
            entity.HasIndex(p => p.PaidAt);

            entity.HasOne(p => p.Member)
                  .WithMany(m => m.Payments)
                  .HasForeignKey(p => p.MemberId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.MonthlyDue)
                  .WithMany(d => d.Payments)
                  .HasForeignKey(p => p.MonthlyDueId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}