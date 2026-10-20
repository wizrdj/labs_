using FluentAssertions;
using SaFit.Domain;

namespace SaFit.Tests;

public class OutfitTests
{
    [Fact]
    public void IsEmpty_true_for_new_outfit_without_items()
    {
        var outfit = new Outfit(Guid.NewGuid(), null, "лук");
        outfit.IsEmpty().Should().BeTrue(); // Items пустые
    }
}