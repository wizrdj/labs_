namespace SaFit.Application.DTOs;

public class UserProfileDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public int WardrobeItemsCount { get; set; }
    public int OutfitsCount { get; set; }
    public int FollowersCount { get; set; }
    public int FollowingCount { get; set; }
}
