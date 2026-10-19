namespace SaFit.Domain;

public class Follow
{
    public Guid FollowerId { get; private set; }     // кто подписался
    public User? Follower { get; private set; }
    public Guid FollowingId { get; private set; }    // на кого подписались
    public User? Following { get; private set; }
      
    public Follow(Guid followerId, Guid followingId)
    {
        FollowerId = followerId;
        FollowingId = followingId;
    }
}
