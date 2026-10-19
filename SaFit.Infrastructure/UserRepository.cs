using SaFit.Domain;

namespace SaFit.Infrastructure;

public class UserRepository : FileStorageRepository<User>, IUserRepository
{
    public UserRepository(string filePath) : base(filePath)
    {
    }

    public async Task<User?> FindByUsernameAsync(string username)
    {
        var found = await FindAsync(u => u.Username == username);
        return found.FirstOrDefault();
    }

    public async Task<bool> ExistsByUsernameAsync(string username)
    {
        var found = await FindAsync(u => u.Username == username);
        return found.Any();
    }
    
    
}