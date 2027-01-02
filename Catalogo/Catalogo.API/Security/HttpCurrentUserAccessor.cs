using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Catalogo.Application.Abstractions;

namespace Catalogo.API.Security;

public sealed class HttpCurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string GetChangedBy()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user is null)
        {
            return "sistema";
        }

        var email = user.FindFirstValue(ClaimTypes.Email)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Email)
            ?? user.FindFirstValue("email");
        if (email is { Length: > 0 })
        {
            return email;
        }

        var name = user.FindFirstValue(ClaimTypes.Name)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Name)
            ?? user.FindFirstValue("name");
        return name is { Length: > 0 } ? name : "sistema";
    }
}
