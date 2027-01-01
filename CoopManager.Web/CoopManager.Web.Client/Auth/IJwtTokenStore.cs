namespace CoopManager.Web.Client.Auth;

public interface IJwtTokenStore
{
    Task<string?> GetTokenAsync();
    Task SetTokenAsync(string token);
    Task ClearTokenAsync();
}
