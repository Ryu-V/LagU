using System.Security.Claims;
using LagU.Services.Abstractions;

namespace LagU.Infrastructure;

public class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _principal = accessor.HttpContext?.User;
    }

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated == true;
    public string? Name => _principal?.Identity?.Name;
    public int? Id => int.TryParse(_principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
