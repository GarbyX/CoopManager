using System.Net.Http.Headers;

namespace CoopManager.Web.Client.Auth;

public static class JwtHttpClientExtensions
{
    public static async Task<HttpResponseMessage> SendWithJwtAsync(
        this HttpClient http,
        IJwtTokenStore tokenStore,
        HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        if (request.Headers.Authorization is null)
        {
            // Read the token in the caller's DI scope, not an IHttpClientFactory handler scope.
            var token = await tokenStore.GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return await http.SendAsync(request, cancellationToken);
    }
}
