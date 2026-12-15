using System.Security.Claims;
using AIBookReader.Application.Common.Abstractions;

namespace AIBookReader.Api.Services;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;

    public CurrentUser(IHttpContextAccessor http) => _http = http;

    public Guid? UserId
    {
        get
        {
            var claim = _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public bool IsAdmin => _http.HttpContext?.User.IsInRole("Admin") ?? false;
}