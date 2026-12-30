namespace CoopManager.Api.Endpoints;

using System.Security.Claims;
using CoopManager.Api.Domain;
using CoopManager.Api.Domain.Entities;
using CoopManager.Api.Infrastructure;
using CoopManager.Api.Infrastructure.Security;
using CoopManager.Shared.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// POST /api/auth/register: Dynamically creates a Member, generates a sequential COOP-YYYY-XXXX membership number, hashes the password, and initializes the member's current monthly due inside a single database transaction.
// POST /api/auth/login: Verifies credentials and returns LoginResponse (including MustChangePassword).
// POST /api/auth/change-password: Verifies the authenticated user's current password, blocks password reuse, updates the hash, clears MustChangePassword, and records PasswordChangedAt.

public static class AuthEndpoints
{
    private const decimal DefaultMonthlyDueAmount = 25_000.00m;

    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/register", RegisterAsync)
             .AllowAnonymous()
             .Produces<RegisterMemberResponse>(StatusCodes.Status201Created)
             .Produces(StatusCodes.Status400BadRequest)
             .Produces(StatusCodes.Status409Conflict);

        group.MapPost("/login", LoginAsync)
             .AllowAnonymous()
             .Produces<LoginResponse>(StatusCodes.Status200OK)
             .Produces(StatusCodes.Status401Unauthorized);

        group.MapPost("/change-password", ChangePasswordAsync)
             .RequireAuthorization()
             .Produces(StatusCodes.Status204NoContent)
             .Produces(StatusCodes.Status400BadRequest)
             .Produces(StatusCodes.Status401Unauthorized);

        return group;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterMemberRequest request,
        CoopDbContext db,
        IPasswordHasher<Member> passwordHasher,
        CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(normalizedEmail) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 8)
        {
            return Results.BadRequest("All fields are required and password must be at least 8 characters.");
        }

        var emailExists = await db.Members.AnyAsync(m => m.Email == normalizedEmail, ct);
        if (emailExists)
        {
            return Results.Conflict("A member with this email address already exists.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var now = DateTimeOffset.UtcNow;
        var memberCount = await db.Members.CountAsync(ct);
        var membershipNumber = $"COOP-{now.Year}-{(memberCount + 1):D4}";

        var member = new Member
        {
            MembershipNumber = membershipNumber,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = request.PhoneNumber.Trim(),
            Role = MemberRole.Member,
            IsActive = true,
            MustChangePassword = false,
            JoinedAt = now
        };
        member.PasswordHash = passwordHasher.HashPassword(member, request.Password);

        // Initialize the new member's current monthly due cycle upon onboarding
        var billingPeriod = $"{now.Year}-{now.Month:D2}";
        var lastDay = DateTime.DaysInMonth(now.Year, now.Month);
        var initialDue = new MonthlyDue
        {
            MemberId = member.Id,
            BillingPeriod = billingPeriod,
            AmountDue = DefaultMonthlyDueAmount,
            AmountPaid = 0m,
            Status = DueStatus.Pending,
            DueDate = new DateOnly(now.Year, now.Month, Math.Min(28, lastDay)),
            CreatedAt = now
        };

        db.Members.Add(member);
        db.MonthlyDues.Add(initialDue);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var response = new RegisterMemberResponse(
            member.Id,
            member.MembershipNumber,
            $"{member.FirstName} {member.LastName}",
            member.Email);

        return Results.Created($"/api/members/{member.Id}", response);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        CoopDbContext db,
        IPasswordHasher<Member> passwordHasher,
        JwtTokenService jwtService,
        CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalizedEmail, ct);

        if (member is null || !member.IsActive)
        {
            return Results.Unauthorized();
        }

        var verifyResult = passwordHasher.VerifyHashedPassword(member, member.PasswordHash, request.Password);
        if (verifyResult == PasswordVerificationResult.Failed)
        {
            return Results.Unauthorized();
        }

        if (verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            member.PasswordHash = passwordHasher.HashPassword(member, request.Password);
            await db.SaveChangesAsync(ct);
        }

        var (token, expiresAt) = jwtService.GenerateToken(member);

        return Results.Ok(new LoginResponse(
            AccessToken: token,
            ExpiresAt: expiresAt,
            MemberId: member.Id,
            MembershipNumber: member.MembershipNumber,
            FullName: $"{member.FirstName} {member.LastName}",
            Role: member.Role.ToString(),
            MustChangePassword: member.MustChangePassword));
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        ClaimsPrincipal user,
        CoopDbContext db,
        IPasswordHasher<Member> passwordHasher,
        CancellationToken ct)
    {
        if (!TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            return Results.BadRequest("New password must be at least 8 characters long.");
        }

        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            return Results.BadRequest("New password must be different from your current password.");
        }

        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == memberId && m.IsActive, ct);
        if (member is null)
        {
            return Results.Unauthorized();
        }

        var verifyResult = passwordHasher.VerifyHashedPassword(member, member.PasswordHash, request.CurrentPassword);
        if (verifyResult == PasswordVerificationResult.Failed)
        {
            return Results.BadRequest("Current password is incorrect.");
        }

        member.PasswordHash = passwordHasher.HashPassword(member, request.NewPassword);
        member.MustChangePassword = false;
        member.PasswordChangedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    internal static bool TryGetMemberId(ClaimsPrincipal user, out Guid memberId)
    {
        var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(rawId, out memberId);
    }
}