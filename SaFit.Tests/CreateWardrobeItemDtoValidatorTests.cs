using FluentAssertions;
using SaFit.Application.DTOs;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class CreateWardrobeItemDtoValidatorTests
{
    [Fact]
    public void ValidDto_PassesValidation()
    {
        var validator = new CreateWardrobeItemDtoValidator();
        var dto = new CreateWardrobeItemDto
        {
            PhotoUrl = "shirt.jpg",
            Color = "red",
            Category = Category.Top,
            Season = Season.Summer,
            Formality = Formality.Casual
        };
        validator.Validate(dto).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyDto_IsInvalid()
    {
        new CreateWardrobeItemDtoValidator().Validate(new CreateWardrobeItemDto()).IsValid.Should().BeFalse();
    }

    [Fact]
    public void InvalidEnum_IsInvalid()
    {
        var dto = new CreateWardrobeItemDto
        {
            PhotoUrl = "shirt.jpg", Color = "red",
            Category = (Category)99, Season = Season.Summer, Formality = Formality.Casual
        };
        new CreateWardrobeItemDtoValidator().Validate(dto).IsValid.Should().BeFalse();
    }
}
