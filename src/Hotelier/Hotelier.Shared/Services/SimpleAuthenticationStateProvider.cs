using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Hotelier.Shared.Services;

public class SimpleAuthenticationStateProvider : AuthenticationStateProvider, IAuthService
{
    private ClaimsPrincipal _currentUser = new(new ClaimsIdentity());

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(new AuthenticationState(_currentUser));
    }

    public Task<bool> LoginAsync(string username, string password)
    {
        var isValid = string.Equals(username, "admin", StringComparison.OrdinalIgnoreCase)
                      && password == "password";

        if (!isValid)
        {
            return Task.FromResult(false);
        }

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, "Admin")
        }, "DummyAuth");

        _currentUser = new ClaimsPrincipal(identity);
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_currentUser)));
        return Task.FromResult(true);
    }

    public Task LogoutAsync()
    {
        _currentUser = new ClaimsPrincipal(new ClaimsIdentity());
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_currentUser)));
        return Task.CompletedTask;
    }

    public bool IsAuthenticated => _currentUser.Identity?.IsAuthenticated == true;
    public string? UserName => _currentUser.Identity?.Name;
}
