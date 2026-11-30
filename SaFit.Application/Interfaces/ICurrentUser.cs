using SaFit.Domain;

namespace SaFit.Application.Interfaces;

// Кто сейчас делает запрос. Реализация в API читает claims из HttpContext.User;
// в тестах подставляется заглушка. Сервисы не знают про HTTP.
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid Id { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsInRole(string role);

    // Admin и Moderator видят и правят всё — это правило из Задания 11.
    bool IsAdmin => IsInRole(RoleNames.Admin);
    bool IsModeratorOrAdmin => IsInRole(RoleNames.Admin) || IsInRole(RoleNames.Moderator);

    // Может ли текущий пользователь трогать ресурс, принадлежащий ownerId.
    bool CanAccess(Guid ownerId) => IsModeratorOrAdmin || ownerId == Id;
}
