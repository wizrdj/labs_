using FluentAssertions;
using SaFit.Domain;

namespace SaFit.Tests;

public class OutfitTests
{
    [Fact]
    public void IsEmpty_true_for_new_outfit_without_items()
    {
        var outfit = new Outfit(Guid.NewGuid(), null, new List<Guid>(), "лук");
        outfit.IsEmpty().Should().BeTrue();
    }

    [Fact]
    public void AddItem_adds_once_and_ignores_duplicates()
    {
        var outfit = new Outfit(Guid.NewGuid(), null, new List<Guid>(), "лук");
        var itemId = Guid.NewGuid();

        outfit.AddItem(itemId);
        outfit.AddItem(itemId); // повтор — не должен задвоить

        outfit.WardrobeItemIds.Should().ContainSingle();
        outfit.IsEmpty().Should().BeFalse();
    }
}