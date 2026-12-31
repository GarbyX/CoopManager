namespace CoopManager.Api.Endpoints;

using System.Security.Claims;
using CoopManager.Api.Domain;
using CoopManager.Api.Domain.Entities;
using CoopManager.Api.Infrastructure;
using CoopManager.Api.Infrastructure.Security;
using CoopManager.Shared.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public static class AuthEndpoints
{
    private const decimal DefaultMonthlyDueAmount = 25_000.00m;
    private const int MaxRegistrationRetries = 3;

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
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var phoneNumber = request.PhoneNumber.Trim();

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            string.IsNullOrWhiteSpace(normalizedEmail) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 8)
        {
            return Results.BadRequest("All fields are required and password must be at least 8 characters.");
        }

        if (await db.Members.AnyAsync(m => m.Email == normalizedEmail, ct))
        {
            return Results.Conflict("A member with this email address already exists.");
        }

        for (var attempt = 1; attempt <= MaxRegistrationRetries; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            var now = DateTimeOffset.UtcNow;
            var existingCount = await db.Members.CountAsync(ct);
            var sequence = existingCount + attempt;
            var membershipNumber = $"COOP-{now.Year}-{sequence:D4}";

            var member = new Member
            {
                MembershipNumber = membershipNumber,
                FirstName = firstName,
                LastName = lastName,
                Email = normalizedEmail,
                PhoneNumber = phoneNumber,
                Role = MemberRole.Member,
                IsActive = true,
                MustChangePassword = false,
                JoinedAt = now
            };
            member.PasswordHash = passwordHasher.HashPassword(member, request.Password);

            var billingPeriod = $"{now.Year}-{now.Month:D2}";
            var lastDay = DateTime.DaysInMonth(now.Year, now.Month);
            var initialDue = new MonthlyDue
            {
                Member = member,
                BillingPeriod = billingPeriod,
                AmountDue = DefaultMonthlyDueAmount,
                AmountPaid = 0m,
                Status = DueStatus.Pending,
                DueDate = new DateOnly(now.Year, now.Month, Math.Min(28, lastDay)),
                CreatedAt = now
            };

            db.Members.Add(member);
            db.MonthlyDues.Add(initialDue);

            try
            {
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);

                var response = new RegisterMemberResponse(
                    member.Id,
                    member.MembershipNumber,
                    $"{member.FirstName} {member.LastName}",
                    member.Email);

                return Results.Created($"/api/members/{member.Id}", response);
            }
            catch (DbUpdateException) when (attempt < MaxRegistrationRetries)
            {
                await transaction.RollbackAsync(ct);
                db.ChangeTracker.Clear();

                if (await db.Members.AnyAsync(m => m.Email == normalizedEmail, ct))
                {
                    return Results.Conflict("A member with this email address already exists.");
                }
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(ct);
                return Results.Conflict("Unable to complete registration due to a conflicting record.");
            }
        }

        return Results.Conflict("Unable to generate a unique membership number. Please try again.");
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