namespace Hotelier.Shared.Services;

public interface IAuthService
{
    public Task<bool> LoginAsync(string username, string password);
    public Task LogoutAsync();
    public bool IsAuthenticated { get; }
    public string? UserName { get; }
}
