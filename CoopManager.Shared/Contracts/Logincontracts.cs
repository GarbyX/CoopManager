namespace CoopManager.Shared.Contracts;

using System.ComponentModel.DataAnnotations;

public sealed class LoginFormModel
{
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}

public sealed record LoginRequest(
    string Email,
    string Password
);

public sealed record LoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid MemberId,
    string MembershipNumber,
    string FullName,
    string Role,
    bool MustChangePassword
);

public sealed record LoginResult(
    bool Success,
    string Message,
    bool MustChangePassword = false
);