using FluentAssertions;
using FluentAssertions.Execution;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Shared.Tests.Models;

/// <summary>
/// Tests for EditedClothingItemDTO (US-004) and the Colour/Notes fields
/// added to the clothing DTOs.
/// </summary>
public class EditedClothingItemDTOTests
{
    [Test]
    public void EditedClothingItemDTO_DefaultConstructor_HasExpectedDefaults()
    {
        // Act
        var dto = new EditedClothingItemDTO();

        // Assert
        using (new AssertionScope())
        {
            dto.Should().NotBeNull();
            dto.Id.Should().Be(0);
            dto.Name.Should().Be(string.Empty);
            dto.Category.Should().Be(ClothingCategory.None);
            dto.Colour.Should().Be(ClothingColour.None);
            dto.Size.Should().Be(ClothingSize.NotSpecified);
            dto.Notes.Should().BeNull();
            dto.ImageBase64.Should().BeNull();
        }
    }

    [Test]
    public void EditedClothingItemDTO_WhenPropertiesAreSet_ReflectsValues()
    {
        // Arrange
        var dto = new EditedClothingItemDTO
        {
            Id = 7,
            Name = "My T-Shirt",
            Category = ClothingCategory.TShirt,
            Colour = ClothingColour.Red,
            Size = ClothingSize.Medium,
            Notes = "Favourite shirt",
            ImageBase64 = "base64data"
        };

        // Assert
        using (new AssertionScope())
        {
            dto.Id.Should().Be(7);
            dto.Name.Should().Be("My T-Shirt");
            dto.Category.Should().Be(ClothingCategory.TShirt);
            dto.Colour.Should().Be(ClothingColour.Red);
            dto.Size.Should().Be(ClothingSize.Medium);
            dto.Notes.Should().Be("Favourite shirt");
            dto.ImageBase64.Should().Be("base64data");
        }
    }

    [Test]
    public void ClothingColour_ContainsAllExpectedValues()
    {
        // Arrange + Act
        var values = Enum.GetValues<ClothingColour>();

        // Assert
        values.Should().BeEquivalentTo(new[]
        {
            ClothingColour.None, ClothingColour.Black, ClothingColour.White,
            ClothingColour.Grey, ClothingColour.Red, ClothingColour.Orange,
            ClothingColour.Yellow, ClothingColour.Green, ClothingColour.Blue,
            ClothingColour.Purple, ClothingColour.Pink, ClothingColour.Brown,
            ClothingColour.Beige, ClothingColour.Multicolour
        });
    }

    [Test]
    public void NewClothingItemDTO_DefaultColourAndNotes_HasExpectedDefaults()
    {
        // Act
        var dto = new NewClothingItemDTO();

        // Assert
        using (new AssertionScope())
        {
            dto.Colour.Should().Be(ClothingColour.None);
            dto.Notes.Should().BeNull();
        }
    }

    [Test]
    public void ClothingItemDTO_DefaultColourAndNotes_HasExpectedDefaults()
    {
        // Act
        var dto = new ClothingItemDTO();

        // Assert
        using (new AssertionScope())
        {
            dto.Colour.Should().Be(ClothingColour.None);
            dto.Notes.Should().BeNull();
        }
    }
}
