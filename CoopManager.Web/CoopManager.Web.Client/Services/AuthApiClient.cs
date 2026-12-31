using System.Net.Http.Json;
using CoopManager.Shared.Contracts;
using CoopManager.Web.Client.Auth;
using Microsoft.AspNetCore.Components.Authorization;

namespace CoopManager.Web.Client.Services;

public sealed class AuthApiClient(
    HttpClient http,
    AuthenticationStateProvider authStateProvider)
{
    public async Task<AuthActionResult> RegisterAsync(RegisterMemberModel model, CancellationToken ct = default)
    {
        var payload = new RegisterMemberRequest(
            model.FirstName.Trim(),
            model.LastName.Trim(),
            model.Email.Trim().ToLowerInvariant(),
            model.PhoneNumber.Trim(),
            model.Password);

        var response = await http.PostAsJsonAsync("api/auth/register", payload, ct);
        if (response.IsSuccessStatusCode)
        {
            var created = await response.Content.ReadFromJsonAsync<RegisterMemberResponse>(cancellationToken: ct);
            return new AuthActionResult(true, "Account created successfully.", created);
        }

        var error = await response.Content.ReadAsStringAsync(ct);
        return new AuthActionResult(false, string.IsNullOrWhiteSpace(error) ? "Registration failed." : error);
    }

    public async Task<LoginResult> LoginAsync(LoginFormModel model, CancellationToken ct = default)
    {
        var payload = new LoginRequest(model.Email.Trim().ToLowerInvariant(), model.Password);
        var response = await http.PostAsJsonAsync("api/auth/login", payload, ct);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(ct);
            return new LoginResult(false, string.IsNullOrWhiteSpace(error) ? "Invalid email or password." : error);
        }

        var authPayload = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: ct);
        if (authPayload is null || string.IsNullOrWhiteSpace(authPayload.AccessToken))
        {
            return new LoginResult(false, "Authentication server returned an empty token.");
        }

        if (authStateProvider is WasmJwtAuthenticationStateProvider wasmProvider)
        {
            await wasmProvider.SetTokenAsync(authPayload.AccessToken);
        }

        return new LoginResult(true, "Signed in successfully.", authPayload.MustChangePassword);
    }

    public async Task<AuthActionResult> ChangePasswordAsync(ChangePasswordModel model, CancellationToken ct = default)
    {
        var payload = new ChangePasswordRequest(model.CurrentPassword, model.NewPassword);
        var response = await http.PostAsJsonAsync("api/auth/change-password", payload, ct);

        if (response.IsSuccessStatusCode)
        {
            return new AuthActionResult(true, "Password updated successfully.");
        }

        var error = await response.Content.ReadAsStringAsync(ct);
        return new AuthActionResult(false, string.IsNullOrWhiteSpace(error) ? "Unable to change password." : error);
    }

    public async Task LogoutAsync()
    {
        if (authStateProvider is WasmJwtAuthenticationStateProvider wasmProvider)
        {
            await wasmProvider.ClearTokenAsync();
        }
    }
}