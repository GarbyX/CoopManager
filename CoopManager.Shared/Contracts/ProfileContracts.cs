namespace CoopManager.Shared.Contracts;

public enum ProfileAvatarStyle
{
    Undisclosed,
    MaleOne,
    MaleTwo,
    FemaleOne,
    FemaleTwo
}

public sealed record CurrencyOption(string Code, string Name, string CultureName);

public static class CurrencyCatalog
{
    public const string DefaultCode = "GBP";

    public static IReadOnlyList<CurrencyOption> Options { get; } =
    [
        new("GBP", "British pound", "en-GB"),
        new("USD", "US dollar", "en-US"),
        new("EUR", "Euro", "en-IE"),
        new("NGN", "Nigerian naira", "en-NG"),
        new("CAD", "Canadian dollar", "en-CA"),
        new("AUD", "Australian dollar", "en-AU")
    ];

    public static bool IsSupported(string? code) =>
        Options.Any(option => string.Equals(option.Code, code, StringComparison.OrdinalIgnoreCase));

    public static string Format(decimal amount, string? code)
    {
        var option = Options.FirstOrDefault(option =>
            string.Equals(option.Code, code, StringComparison.OrdinalIgnoreCase))
            ?? Options.First(option => option.Code == DefaultCode);

        return amount.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo(option.CultureName));
    }
}

public sealed class EditMemberProfileModel
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(32)]
    public string PhoneNumber { get; set; } = string.Empty;

    public ProfileAvatarStyle AvatarStyle { get; set; } = ProfileAvatarStyle.Undisclosed;

    [System.ComponentModel.DataAnnotations.Required]
    public string CurrencyCode { get; set; } = CurrencyCatalog.DefaultCode;
}

public sealed record MemberProfileResponse(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string MembershipNumber,
    ProfileAvatarStyle AvatarStyle,
    string CurrencyCode);

public sealed record UpdateMemberProfileRequest(
    string FirstName,
    string LastName,
    string PhoneNumber,
    ProfileAvatarStyle AvatarStyle,
    string CurrencyCode);
