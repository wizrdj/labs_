namespace SaFit.Application.Common;

// Ресурс, у которого есть владелец. Нужен для resource-based authorization:
// handler ResourceOwnerRequirement сравнивает UserId ресурса с текущим пользователем.
public interface IOwnedResource
{
    Guid UserId { get; }
}
