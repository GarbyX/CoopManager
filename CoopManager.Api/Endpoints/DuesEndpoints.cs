namespace CoopManager.Api.Endpoints;

using System.Security.Claims;
using System.Security.Cryptography;
using CoopManager.Api.Domain;
using CoopManager.Api.Domain.Entities;
using CoopManager.Api.Infrastructure;
using CoopManager.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

// GET /api/dues/current-and-upcoming: Returns the authenticated member's monthly obligations sorted newest-first.
// GET /api/dues/history: Returns confirmed payment receipts joined with their billing period.
// POST /api/dues/pay: Executes inside an EF Core transaction, validates remaining balance, creates an immutable DuesPayment receipt, updates MonthlyDue.AmountPaid and Status (PartiallyPaid vs Paid), increments Member.TotalContributions, and catches DbUpdateConcurrencyException if two requests race on the same due.

public static class DuesEndpoints
{
    public static RouteGroupBuilder MapDuesEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/dues")
                          .RequireAuthorization()
                          .WithTags("Monthly Dues");

        group.MapGet("/current-and-upcoming", GetMemberDuesAsync)
             .Produces<List<MonthlyDueItemDto>>(StatusCodes.Status200OK);

        group.MapGet("/history", GetPaymentHistoryAsync)
             .Produces<List<DuesPaymentHistoryItemDto>>(StatusCodes.Status200OK);

        group.MapPost("/pay", PayMonthlyDueAsync)
             .Produces<DuesPaymentHistoryItemDto>(StatusCodes.Status200OK)
             .Produces(StatusCodes.Status400BadRequest)
             .Produces(StatusCodes.Status404NotFound)
             .Produces(StatusCodes.Status409Conflict);

        return group;
    }

    private static async Task<IResult> GetMemberDuesAsync(
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        var dues = await db.MonthlyDues
            .AsNoTracking()
            .Where(d => d.MemberId == memberId)
            .OrderByDescending(d => d.BillingPeriod)
            .Select(d => new MonthlyDueItemDto(
                d.Id,
                d.BillingPeriod,
                d.AmountDue,
                d.AmountPaid,
                (DueStatusDto)d.Status,
                d.DueDate,
                d.SettledAt))
            .ToListAsync(ct);

        return Results.Ok(dues);
    }

    private static async Task<IResult> GetPaymentHistoryAsync(
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        var history = await db.DuesPayments
            .AsNoTracking()
            .Where(p => p.MemberId == memberId)
            .OrderByDescending(p => p.PaidAt)
            .Select(p => new DuesPaymentHistoryItemDto(
                p.Id,
                p.MonthlyDueId,
                p.MonthlyDue.BillingPeriod,
                p.PaymentReference,
                p.Amount,
                (PaymentMethodDto)p.Method,
                p.Notes,
                p.PaidAt))
            .ToListAsync(ct);

        return Results.Ok(history);
    }

    private static async Task<IResult> PayMonthlyDueAsync(
        PayMonthlyDueRequest request,
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        if (request.Amount <= 0m)
        {
            return Results.BadRequest("Payment amount must be greater than zero.");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), (int)request.Method))
        {
            return Results.BadRequest("Invalid payment method.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var due = await db.MonthlyDues
            .Include(d => d.Member)
            .FirstOrDefaultAsync(d => d.Id == request.MonthlyDueId && d.MemberId == memberId, ct);

        if (due is null)
        {
            return Results.NotFound("Monthly due obligation was not found.");
        }

        var remainingBalance = due.AmountDue - due.AmountPaid;
        if (remainingBalance <= 0m || due.Status == DueStatus.Paid)
        {
            return Results.Conflict("This monthly due has already been settled in full.");
        }

        if (request.Amount > remainingBalance)
        {
            var currencyCode = due.Member.CurrencyCode;
            return Results.BadRequest(
                $"Payment amount ({CurrencyCatalog.Format(request.Amount, currencyCode)}) exceeds remaining balance ({CurrencyCatalog.Format(remainingBalance, currencyCode)}).");
        }

        var paidAt = DateTimeOffset.UtcNow;
        var reference = GeneratePaymentReference(due.BillingPeriod);

        var payment = new DuesPayment
        {
            MemberId = memberId,
            MonthlyDueId = due.Id,
            PaymentReference = reference,
            Amount = request.Amount,
            Method = (PaymentMethod)request.Method,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            PaidAt = paidAt
        };

        due.AmountPaid += request.Amount;
        due.Member.TotalContributions += request.Amount;

        if (due.AmountPaid >= due.AmountDue)
        {
            due.Status = DueStatus.Paid;
            due.SettledAt = paidAt;
        }
        else
        {
            due.Status = DueStatus.PartiallyPaid;
        }

        db.DuesPayments.Add(payment);

        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(ct);
            return Results.Conflict("This due was modified by another request. Please refresh and try again.");
        }

        var receipt = new DuesPaymentHistoryItemDto(
            payment.Id,
            due.Id,
            due.BillingPeriod,
            payment.PaymentReference,
            payment.Amount,
            request.Method,
            payment.Notes,
            payment.PaidAt);

        return Results.Ok(receipt);
    }

    private static string GeneratePaymentReference(string billingPeriod)
    {
        var compactPeriod = billingPeriod.Replace("-", string.Empty);
        var randomSuffix = RandomNumberGenerator.GetHexString(6);
        return $"COOP-{compactPeriod}-{randomSuffix}";
    }
}