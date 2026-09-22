namespace SaFit.Server.Models;

public class ProjectState
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime CreatedAt { get; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private readonly List<WardrobeItem> _items = new List<WardrobeItem>();

    public void AddItem(string name, string category)
    {
        lock (_lock)
        {
            _items.Add(new WardrobeItem(name, category));
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public IReadOnlyList<WardrobeItem> Items
    {
        get
        {
            lock (_lock)
            {
                return _items.ToList(); // ← копия списка, снятая под замком
            }
        }
    }

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _items.Count;
            }
        }
    }

    public bool HasItems()
    {
        return Count > 0;
    }

    private readonly object _lock = new object();
}