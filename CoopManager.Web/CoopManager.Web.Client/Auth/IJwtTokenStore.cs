namespace CoopManager.Web.Client.Auth;

public interface IJwtTokenStore
{
    Task SetTokenAsync(string token);
    Task ClearTokenAsync();
}
