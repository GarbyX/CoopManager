using System.Net.Http.Headers;
using System.Net.Http.Json;
using CoopManager.Shared.Contracts;
using CoopManager.Web.Client.Auth;

namespace CoopManager.Web.Client.Services;

public sealed class ProfileApiClient(HttpClient http, IJwtTokenStore tokenStore)
{
    public async Task<MemberProfileResponse> GetProfileAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/profile");
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<MemberProfileResponse>(cancellationToken: ct)
            ?? throw new InvalidDataException("The profile service returned an empty response.");
    }

    public async Task<MemberProfileResponse> UpdateProfileAsync(
        EditMemberProfileModel model,
        CancellationToken ct = default)
    {
        var payload = new UpdateMemberProfileRequest(
            model.FirstName.Trim(),
            model.LastName.Trim(),
            model.PhoneNumber.Trim(),
            model.AvatarStyle,
            model.CurrencyCode);
        using var request = new HttpRequestMessage(HttpMethod.Put, "api/profile")
        {
            Content = JsonContent.Create(payload)
        };
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadFromJsonAsync<MemberProfileResponse>(cancellationToken: ct)
            ?? throw new InvalidDataException("The profile service returned an empty response.");
    }

    public async Task<string?> GetAvatarDataUrlAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/profile/avatar");
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, ct);
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? throw new InvalidDataException("The profile photo response did not specify an image type.");
        return $"data:{contentType};base64,{Convert.ToBase64String(bytes)}";
    }

    public async Task UploadAvatarAsync(
        Stream image,
        string contentType,
        CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        var imageContent = new StreamContent(image);
        imageContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(imageContent, "image", "profile-image");

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/profile/avatar")
        {
            Content = content
        };
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task DeleteAvatarAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, "api/profile/avatar");
        using var response = await http.SendWithJwtAsync(tokenStore, request, ct);
        await EnsureSuccessAsync(response, ct);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException(
            string.IsNullOrWhiteSpace(message)
                ? $"The profile request failed with status {(int)response.StatusCode}."
                : message,
            null,
            response.StatusCode);
    }
}
