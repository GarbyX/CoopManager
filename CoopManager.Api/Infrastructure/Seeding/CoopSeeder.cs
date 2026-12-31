namespace CoopManager.Api.Infrastructure.Seeding;

using CoopManager.Api.Domain;
using CoopManager.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public sealed class CoopDemoSeeder(
    CoopDbContext dbContext,
    IPasswordHasher<Member> passwordHasher,
    IConfiguration configuration,
    ILogger<CoopDemoSeeder> logger)
{
    private const decimal StandardMonthlyDue = 25_000.00m;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await dbContext.Database.MigrateAsync(ct);

        if (await dbContext.Members.AnyAsync(ct))
        {
            logger.LogInformation("Database already contains members; skipping demo seed.");
            return;
        }

        var demoPassword = configuration["DemoSeed:DefaultPassword"]
            ?? Environment.GetEnvironmentVariable("DEMO_SEED_PASSWORD")
            ?? throw new InvalidOperationException(
                "Set 'DemoSeed:DefaultPassword' or 'DEMO_SEED_PASSWORD' before running the demo seeder.");

        // var baseTimestamp = new DateTimeOffset(2026, 8, 15, 9, 0, 0, TimeSpan.FromHours(1));
        
        var baseTimestamp = new DateTimeOffset(2026, 8, 15, 8, 0, 0, TimeSpan.Zero); // 09:00 WAT in UTC

        var seedSpecs = new[]
        {
            new MemberSeedSpec(
                "COOP-2026-0001", "Chinedu", "Okafor", "chinedu.okafor@coopdemo.ng", "+2348031110001",
                MemberRole.Admin, MustChangePassword: false,
                PaidPeriods: ["2026-09", "2026-10", "2026-11", "2026-12"],
                PartialPeriod: null, PartialAmount: 0m),

            new MemberSeedSpec(
                "COOP-2026-0002", "Amina", "Bello", "amina.bello@coopdemo.ng", "+2348031110002",
                MemberRole.Treasurer, MustChangePassword: false,
                PaidPeriods: ["2026-09", "2026-10", "2026-11", "2026-12"],
                PartialPeriod: null, PartialAmount: 0m),

            new MemberSeedSpec(
                "COOP-2026-0003", "Tunde", "Adeyemi", "tunde.adeyemi@coopdemo.ng", "+2348031110003",
                MemberRole.Member, MustChangePassword: false,
                PaidPeriods: ["2026-09", "2026-10"],
                PartialPeriod: "2026-11", PartialAmount: 15_000.00m),

            new MemberSeedSpec(
                "COOP-2026-0004", "Ngozi", "Eze", "ngozi.eze@coopdemo.ng", "+2348031110004",
                MemberRole.Member, MustChangePassword: false,
                PaidPeriods: ["2026-09"],
                PartialPeriod: null, PartialAmount: 0m),

            new MemberSeedSpec(
                "COOP-2026-0005", "Ibrahim", "Musa", "ibrahim.musa@coopdemo.ng", "+2348031110005",
                MemberRole.Member, MustChangePassword: true,
                PaidPeriods: ["2026-09", "2026-10", "2026-11"],
                PartialPeriod: null, PartialAmount: 0m),

            new MemberSeedSpec(
                "COOP-2026-0006", "Funke", "Balogun", "funke.balogun@coopdemo.ng", "+2348031110006",
                MemberRole.Member, MustChangePassword: false,
                PaidPeriods: ["2026-09", "2026-10", "2026-11", "2026-12"],
                PartialPeriod: null, PartialAmount: 0m)
        };

        var billingCycles = new[]
        {
            (Period: "2026-09", DueDate: new DateOnly(2026, 9, 28)),
            (Period: "2026-10", DueDate: new DateOnly(2026, 10, 28)),
            (Period: "2026-11", DueDate: new DateOnly(2026, 11, 28)),
            (Period: "2026-12", DueDate: new DateOnly(2026, 12, 28))
        };

        var strategy = dbContext.Database.CreateExecutionStrategy();
        var seededCounts = (Members: 0, Dues: 0, Payments: 0);

        await strategy.ExecuteAsync(async () =>
        {
            if (await dbContext.Members.AnyAsync(ct))
            {
                return;
            }

            dbContext.ChangeTracker.Clear();

            var members = new List<Member>();
            var dues = new List<MonthlyDue>();
            var payments = new List<DuesPayment>();
            var sequence = 1001;

            for (var i = 0; i < seedSpecs.Length; i++)
            {
                var spec = seedSpecs[i];
                var member = new Member
                {
                    MembershipNumber = spec.MembershipNumber,
                    FirstName = spec.FirstName,
                    LastName = spec.LastName,
                    Email = spec.Email,
                    PhoneNumber = spec.PhoneNumber,
                    Role = spec.Role,
                    MustChangePassword = spec.MustChangePassword,
                    IsActive = true,
                    JoinedAt = baseTimestamp.AddDays(i)
                };
                member.PasswordHash = passwordHasher.HashPassword(member, demoPassword);

                var memberTotalPaid = 0m;

                foreach (var cycle in billingCycles)
                {
                    var isFullyPaid = spec.PaidPeriods.Contains(cycle.Period);
                    var isPartial = string.Equals(spec.PartialPeriod, cycle.Period, StringComparison.Ordinal);

                    var amountPaid = isFullyPaid
                        ? StandardMonthlyDue
                        : isPartial
                            ? spec.PartialAmount
                            : 0m;

                    var status = amountPaid >= StandardMonthlyDue
                        ? DueStatus.Paid
                        : amountPaid > 0m
                            ? DueStatus.PartiallyPaid
                            : cycle.Period is "2026-09" or "2026-10" or "2026-11"
                                ? DueStatus.Overdue
                                : DueStatus.Pending;

                    // var paidTimestamp = new DateTimeOffset(
                       // cycle.DueDate.Year, cycle.DueDate.Month, 20, 14, 15, 0, TimeSpan.FromHours(1));

                       var paidTimestamp = new DateTimeOffset(
                           cycle.DueDate.Year, cycle.DueDate.Month, 20, 13, 15, 0, TimeSpan.Zero); // 14:15 WAT in UTC
                       
                    var due = new MonthlyDue
                    {
                        MemberId = member.Id,
                        BillingPeriod = cycle.Period,
                        AmountDue = StandardMonthlyDue,
                        AmountPaid = amountPaid,
                        Status = status,
                        DueDate = cycle.DueDate,
                        // CreatedAt = new DateTimeOffset(cycle.DueDate.Year, cycle.DueDate.Month, 1, 8, 0, 0, TimeSpan.FromHours(1)),
                        CreatedAt = new DateTimeOffset(cycle.DueDate.Year, cycle.DueDate.Month, 1, 7, 0, 0, TimeSpan.Zero), // 08:00 WAT in UTC
                        SettledAt = status == DueStatus.Paid ? paidTimestamp : null
                    };

                    dues.Add(due);

                    if (amountPaid > 0m)
                    {
                        sequence++;
                        var method = (sequence % 3) switch
                        {
                            0 => PaymentMethod.BankTransfer,
                            1 => PaymentMethod.Card,
                            _ => PaymentMethod.Ussd
                        };

                        payments.Add(new DuesPayment
                        {
                            MemberId = member.Id,
                            MonthlyDueId = due.Id,
                            PaymentReference = $"COOP-{cycle.Period.Replace("-", "")}-{sequence}",
                            Amount = amountPaid,
                            Method = method,
                            Notes = status == DueStatus.PartiallyPaid
                                ? "Initial part-payment toward monthly contribution"
                                : $"Monthly cooperative dues ({cycle.Period})",
                            PaidAt = paidTimestamp
                        });

                        memberTotalPaid += amountPaid;
                    }
                }

                member.TotalContributions = memberTotalPaid;
                members.Add(member);
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

            dbContext.Members.AddRange(members);
            dbContext.MonthlyDues.AddRange(dues);
            dbContext.DuesPayments.AddRange(payments);

            await dbContext.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            seededCounts = (members.Count, dues.Count, payments.Count);
        });

        if (seededCounts.Members > 0)
        {
            logger.LogInformation(
                "Seeded {MemberCount} cooperative members, {DueCount} monthly dues, and {PaymentCount} payment receipts.",
                seededCounts.Members, seededCounts.Dues, seededCounts.Payments);
        }
    }

    private sealed record MemberSeedSpec(
        string MembershipNumber,
        string FirstName,
        string LastName,
        string Email,
        string PhoneNumber,
        MemberRole Role,
        bool MustChangePassword,
        string[] PaidPeriods,
        string? PartialPeriod,
        decimal PartialAmount);
}