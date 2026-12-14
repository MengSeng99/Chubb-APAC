using System.Security.Claims;
using Claims.Application.Common.Interfaces;
using Claims.Domain.Enums;

namespace Claims.API.Security;

/// <summary>
/// Reads the caller identity only from the validated token. Client-supplied user or role
/// values are never trusted.
/// </summary>
public sealed class CurrentUserService : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public Guid UserId
    {
        get
        {
            var value = Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : Guid.Empty;
        }
    }

    public string Email => Principal?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    // -1 rather than a real role, so an anonymous caller can never be treated as a claimant.
    public UserRole Role => Enum.TryParse<UserRole>(Principal?.FindFirstValue(ClaimTypes.Role), out var role)
        ? role
        : (UserRole)(-1);

    public MarketCode? Market => Enum.TryParse<MarketCode>(Principal?.FindFirstValue("market"), out var market)
        ? market
        : null;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
}
