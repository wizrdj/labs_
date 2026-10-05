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
            UserId = Guid.NewGuid(),
            PhotoUrl = "shirt.jpg",
            Color = "red",
            Category = Category.Top,
            Season = Season.Summer,
            Formality = Formality.Casual
        };       
        var result = validator.Validate(dto);
        result.IsValid.Should().BeTrue();
    }
    
    [Fact] 
    public void EmptyDto_IsInvalid()
    {
        var validator = new CreateWardrobeItemDtoValidator();
        var dto = new CreateWardrobeItemDto
        {};       
        var result = validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }
    [Fact] 
    public void InvalidEnum_IsInvalid()
    {
        var validator = new CreateWardrobeItemDtoValidator();
        var dto = new CreateWardrobeItemDto
        {
            UserId = Guid.NewGuid(),
            PhotoUrl = "shirt.jpg",
            Color = "red",
            Category = (Category)99,
            Season = Season.Summer,
            Formality = Formality.Casual

        };       
        var result = validator.Validate(dto);
        result.IsValid.Should().BeFalse();
    }
}
