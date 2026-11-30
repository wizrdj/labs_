using System.Security.Claims;
using SaFit.Application.Interfaces;

namespace SaFit.API.Auth;

// Текущий пользователь из HttpContext.User — claims, которые JwtBearer-middleware достал из токена.
// Scoped: один на запрос. Сервисы получают ICurrentUser и не знают, что за ним HTTP.
public class CurrentUser : ICurrentUser, IRequestContext
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid Id
    {
        get
        {
            var raw = Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
        }
    }

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? new List<string>();

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    // IRequestContext — для журнала безопасности
    public string IpAddress => _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    public string UserAgent
    {
        get
        {
            var ua = _accessor.HttpContext?.Request.Headers.UserAgent.ToString() ?? "unknown";
            return ua.Length > 500 ? ua[..500] : ua;
        }
    }
}
