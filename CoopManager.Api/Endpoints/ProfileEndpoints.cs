namespace CoopManager.Api.Endpoints;

using System.Security.Claims;
using System.Text.RegularExpressions;
using CoopManager.Api.Domain.Entities;
using CoopManager.Api.Infrastructure;
using CoopManager.Shared.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public static partial class ProfileEndpoints
{
    private const int MaxAvatarBytes = 2 * 1024 * 1024;

    public static RouteGroupBuilder MapProfileEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/profile")
            .RequireAuthorization()
            .WithTags("Member Profile");

        group.MapGet("/", GetProfileAsync);
        group.MapPut("/", UpdateProfileAsync);
        group.MapGet("/avatar", GetAvatarAsync);
        group.MapPost("/avatar", UploadAvatarAsync)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MaxAvatarBytes + 64 * 1024));
        group.MapDelete("/avatar", DeleteAvatarAsync);

        return group;
    }

    private static async Task<IResult> GetProfileAsync(
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        var profile = await db.Members
            .AsNoTracking()
            .Where(member => member.Id == memberId && member.IsActive)
            .Select(member => new MemberProfileResponse(
                member.FirstName,
                member.LastName,
                member.Email,
                member.PhoneNumber,
                member.MembershipNumber,
                member.AvatarStyle,
                member.CurrencyCode))
            .FirstOrDefaultAsync(ct);

        return profile is null ? Results.Unauthorized() : Results.Ok(profile);
    }

    private static async Task<IResult> UpdateProfileAsync(
        UpdateMemberProfileRequest request,
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        var firstName = request.FirstName?.Trim();
        var lastName = request.LastName?.Trim();
        var phoneNumber = request.PhoneNumber?.Trim();
        var currencyCode = request.CurrencyCode?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(firstName) || firstName.Length is < 2 or > 100 ||
            string.IsNullOrWhiteSpace(lastName) || lastName.Length is < 2 or > 100)
        {
            return Results.BadRequest("First and last names must each be between 2 and 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(phoneNumber) || phoneNumber.Length > 32 ||
            !PhoneNumberPattern().IsMatch(phoneNumber))
        {
            return Results.BadRequest("Enter a phone number containing 10 to 15 digits.");
        }

        if (!Enum.IsDefined(request.AvatarStyle))
        {
            return Results.BadRequest("Choose a valid default avatar.");
        }

        if (!CurrencyCatalog.IsSupported(currencyCode))
        {
            return Results.BadRequest("Choose a supported currency.");
        }

        var member = await db.Members.FirstOrDefaultAsync(
            item => item.Id == memberId && item.IsActive,
            ct);

        if (member is null)
        {
            return Results.Unauthorized();
        }

        member.FirstName = firstName;
        member.LastName = lastName;
        member.PhoneNumber = phoneNumber;
        member.AvatarStyle = request.AvatarStyle;
        member.CurrencyCode = currencyCode!;
        await db.SaveChangesAsync(ct);

        return Results.Ok(new MemberProfileResponse(
            member.FirstName,
            member.LastName,
            member.Email,
            member.PhoneNumber,
            member.MembershipNumber,
            member.AvatarStyle,
            member.CurrencyCode));
    }

    private static async Task<IResult> GetAvatarAsync(
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        var avatar = await db.MemberAvatars
            .AsNoTracking()
            .Where(item => item.MemberId == memberId)
            .Select(item => new { item.ImageData, item.ContentType })
            .FirstOrDefaultAsync(ct);

        return avatar is null
            ? Results.NotFound()
            : Results.File(avatar.ImageData, avatar.ContentType);
    }

    private static async Task<IResult> UploadAvatarAsync(
        IFormFile image,
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        if (image.Length is <= 0 or > MaxAvatarBytes)
        {
            return Results.BadRequest("Choose an image no larger than 2 MB.");
        }

        await using var input = image.OpenReadStream();
        using var output = new MemoryStream((int)image.Length);
        await input.CopyToAsync(output, ct);
        var imageData = output.ToArray();
        var contentType = DetectImageContentType(imageData);
        if (contentType is null)
        {
            return Results.BadRequest("Upload a valid PNG, JPEG, or WebP image.");
        }

        var memberExists = await db.Members.AnyAsync(
            member => member.Id == memberId && member.IsActive,
            ct);
        if (!memberExists)
        {
            return Results.Unauthorized();
        }

        var avatar = await db.MemberAvatars.FindAsync([memberId], ct);
        if (avatar is null)
        {
            db.MemberAvatars.Add(new MemberAvatar
            {
                MemberId = memberId,
                ImageData = imageData,
                ContentType = contentType,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            avatar.ImageData = imageData;
            avatar.ContentType = contentType;
            avatar.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAvatarAsync(
        ClaimsPrincipal user,
        CoopDbContext db,
        CancellationToken ct)
    {
        if (!AuthEndpoints.TryGetMemberId(user, out var memberId))
        {
            return Results.Unauthorized();
        }

        var avatar = await db.MemberAvatars.FindAsync([memberId], ct);
        if (avatar is not null)
        {
            db.MemberAvatars.Remove(avatar);
            await db.SaveChangesAsync(ct);
        }

        return Results.NoContent();
    }

    private static string? DetectImageContentType(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 8 &&
            data[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        {
            return "image/png";
        }

        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (data.Length >= 12 &&
            data[..4].SequenceEqual("RIFF"u8) &&
            data[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }

    [GeneratedRegex(@"^\+?[0-9\s\-]{10,15}$", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneNumberPattern();
}
