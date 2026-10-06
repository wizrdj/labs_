namespace SaFit.Domain;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
    Task DeleteAsync(Guid id);

    Task<User> CreateAsync(User user);
    Task<User> UpdateAsync(User user);

    Task<IEnumerable<User>> GetAllAsync();

    Task<User?> FindByUsernameAsync(string username);
    Task<bool> ExistsByUsernameAsync(string username);
}