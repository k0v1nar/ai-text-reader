using AIBookReader.Contracts.Http.Auth;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Logging;

namespace AIBookReader.Front.Services;

public sealed class AuthState
{
    private const string KeyAccess = "auth.access";
    private const string KeyRefresh = "auth.refresh";
    private const string KeyUserId = "auth.userId";
    private const string KeyUsername = "auth.username";
    private const string KeyRole = "auth.role";

    private readonly ProtectedLocalStorage _storage;
    private readonly ILogger<AuthState> _log;

    private Task? _loadTask;

    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Username { get; private set; }
    public string? Role { get; private set; }

    public bool IsAuthenticated => !string.IsNullOrEmpty(AccessToken);
    public bool IsAdmin => Role == "Admin";
    public bool IsLoaded => _loadTask is { IsCompleted: true };

    public event Action? Changed;

    public AuthState(ProtectedLocalStorage storage, ILogger<AuthState> log)
    {
        _storage = storage;
        _log = log;
    }

    public async Task LoadAsync()
    {
        if (_loadTask is not null)
        {
            await _loadTask;
            return;
        }

        _loadTask = LoadCoreAsync();
        await _loadTask;
    }

    private async Task LoadCoreAsync()
    {
        try
        {
            var access = await _storage.GetAsync<string>(KeyAccess);
            if (access.Success && !string.IsNullOrEmpty(access.Value))
            {
                var refresh = await _storage.GetAsync<string>(KeyRefresh);
                var userId = await _storage.GetAsync<Guid>(KeyUserId);
                var username = await _storage.GetAsync<string>(KeyUsername);
                var role = await _storage.GetAsync<string>(KeyRole);

                AccessToken = access.Value;
                RefreshToken = refresh.Success ? refresh.Value : null;
                UserId = userId.Success && userId.Value != Guid.Empty ? userId.Value : null;
                Username = username.Success ? username.Value : null;
                Role = role.Success ? role.Value : null;
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to load auth from session storage");
        }

        Changed?.Invoke();
    }

    public async Task SetAuthAsync(LoginResponse response)
    {
        AccessToken = response.AccessToken;
        RefreshToken = response.RefreshToken;
        UserId = response.User.Id;
        Username = response.User.Username;
        Role = response.User.Role;
        await SaveAsync();
        Changed?.Invoke();
    }

    public async Task UpdateTokensAsync(string accessToken, string refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        await SaveAsync();
        Changed?.Invoke();
    }

    public async Task ClearAsync()
    {
        AccessToken = null;
        RefreshToken = null;
        UserId = null;
        Username = null;
        Role = null;

        try
        {
            await _storage.DeleteAsync(KeyAccess);
            await _storage.DeleteAsync(KeyRefresh);
            await _storage.DeleteAsync(KeyUserId);
            await _storage.DeleteAsync(KeyUsername);
            await _storage.DeleteAsync(KeyRole);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to clear auth from session storage");
        }

        Changed?.Invoke();
    }

    private async Task SaveAsync()
    {
        try
        {
            if (AccessToken is not null) await _storage.SetAsync(KeyAccess, AccessToken);
            if (RefreshToken is not null) await _storage.SetAsync(KeyRefresh, RefreshToken);
            if (UserId is not null) await _storage.SetAsync(KeyUserId, UserId.Value);
            if (Username is not null) await _storage.SetAsync(KeyUsername, Username);
            if (Role is not null) await _storage.SetAsync(KeyRole, Role);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to save auth to session storage");
        }
    }
}