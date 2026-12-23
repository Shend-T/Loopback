using System.Security.Claims;
using backend.Models;

namespace backend.Auth;

public static class ClaimsPrincipalExtensions
{
    public static CallerContext ToCallerContext(this ClaimsPrincipal user) =>
        new CallerContext(
            Id: int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
            OrganizationId: int.Parse(user.FindFirstValue("organizationId")!),
            Role: Enum.Parse<UserRole>(user.FindFirstValue(ClaimTypes.Role)!)
        );
}
