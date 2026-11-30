using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace SaFit.API.Authorization;

// Custom requirement #1: пользователю не меньше N лет. Возраст считаем по claim DateOfBirth из токена.
public class MinimumAgeRequirement : IAuthorizationRequirement
{
    public int MinimumAge { get; }
    public MinimumAgeRequirement(int minimumAge) => MinimumAge = minimumAge;
}

public class MinimumAgeHandler : AuthorizationHandler<MinimumAgeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, MinimumAgeRequirement requirement)
    {
        var dobClaim = context.User.FindFirst(ClaimTypes.DateOfBirth)?.Value;
        if (dobClaim == null || !DateTime.TryParse(dobClaim, out var dob))
            return Task.CompletedTask;   // нет даты рождения — требование не выполнено (не Fail, просто не Succeed)

        var today = DateTime.UtcNow.Date;
        var age = today.Year - dob.Year;
        if (dob.Date > today.AddYears(-age)) age--;

        if (age >= requirement.MinimumAge)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
