using FluentAssertions;
using FluentAssertions.Execution;
using WardrobeManager.Shared.DTOs;
using WardrobeManager.Shared.Enums;
using WardrobeManager.Shared.StaticResources;

namespace WardrobeManager.Shared.Tests.StaticResources;

public class StaticValidatorsTests
{
    #region NewClothingItemDTO

    [Test]
    public void Validate_NewClothingItemDTO_WithValidName_ReturnsSuccess()
    {
        // Arrange
        var dto = new NewClothingItemDTO { Name = "My Jeans", Category = ClothingCategory.Jeans };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        using (new AssertionScope())
        {
            result.Success.Should().BeTrue();
            result.Message.Should().Be(string.Empty);
        }
    }

    [Test]
    public void Validate_NewClothingItemDTO_WithEmptyName_ReturnsFailure()
    {
        // Arrange
        var dto = new NewClothingItemDTO { Name = "", Category = ClothingCategory.Jeans };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        using (new AssertionScope())
        {
            result.Success.Should().BeFalse();
            result.Message.Should().NotBeNullOrEmpty();
        }
    }

    [Test]
    public void Validate_NewClothingItemDTO_WithTooLongName_ReturnsFailure()
    {
        // Arrange
        var dto = new NewClothingItemDTO { Name = new string('a', 51), Category = ClothingCategory.Jeans };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeFalse();
    }

    [Test]
    public void Validate_NewClothingItemDTO_WithNameAtMaxLength_ReturnsSuccess()
    {
        // Arrange
        var dto = new NewClothingItemDTO { Name = new string('a', 50), Category = ClothingCategory.Jeans };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeTrue();
    }

    [Test]
    public void Validate_NewClothingItemDTO_WithTooLongNotes_ReturnsFailure()
    {
        // Arrange
        var dto = new NewClothingItemDTO { Name = "My Jeans", Notes = new string('a', 501) };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeFalse();
    }

    [Test]
    public void Validate_NewClothingItemDTO_WithNotesAtMaxLength_ReturnsSuccess()
    {
        // Arrange
        var dto = new NewClothingItemDTO { Name = "My Jeans", Notes = new string('a', 500) };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeTrue();
    }

    #endregion

    #region EditedClothingItemDTO

    [Test]
    public void Validate_EditedClothingItemDTO_WithValidFields_ReturnsSuccess()
    {
        // Arrange
        var dto = new EditedClothingItemDTO
        {
            Id = 1, Name = "My Jeans", Category = ClothingCategory.Jeans,
            Colour = ClothingColour.Blue, Size = ClothingSize.Medium, Notes = "Goes with everything"
        };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        using (new AssertionScope())
        {
            result.Success.Should().BeTrue();
            result.Message.Should().Be(string.Empty);
        }
    }

    [Test]
    public void Validate_EditedClothingItemDTO_WithEmptyName_ReturnsFailure()
    {
        // Arrange
        var dto = new EditedClothingItemDTO { Id = 1, Name = "" };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeFalse();
    }

    [Test]
    public void Validate_EditedClothingItemDTO_WithTooLongName_ReturnsFailure()
    {
        // Arrange
        var dto = new EditedClothingItemDTO { Id = 1, Name = new string('a', 51) };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeFalse();
    }

    [Test]
    public void Validate_EditedClothingItemDTO_WithTooLongNotes_ReturnsFailure()
    {
        // Arrange
        var dto = new EditedClothingItemDTO { Id = 1, Name = "My Jeans", Notes = new string('a', 501) };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeFalse();
    }

    [Test]
    public void Validate_EditedClothingItemDTO_WithNullNotes_ReturnsSuccess()
    {
        // Arrange - notes are optional
        var dto = new EditedClothingItemDTO { Id = 1, Name = "My Jeans", Notes = null };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeTrue();
    }

    #endregion

    #region Null input

    [Test]
    public void Validate_WhenInputIsNull_ReturnsFailure()
    {
        // Act
        var result = StaticValidators.Validate<NewClothingItemDTO>(null!);

        // Assert
        using (new AssertionScope())
        {
            result.Success.Should().BeFalse();
            result.Message.Should().Contain("null");
        }
    }

    #endregion

    #region Image count limits

    [Test]
    public void Validate_NewClothingItemDTO_MoreThanFiveImages_ReturnsFailure()
    {
        // Arrange
        var dto = new NewClothingItemDTO
        {
            Name = "test",
            ImageBase64s = new List<string> { "a", "b", "c", "d", "e", "f" },
        };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("at most 5 images");
    }

    [Test]
    public void Validate_NewClothingItemDTO_FiveImages_ReturnsSuccess()
    {
        // Arrange
        var dto = new NewClothingItemDTO
        {
            Name = "test",
            ImageBase64s = new List<string> { "a", "b", "c", "d", "e" },
        };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeTrue();
    }

    [Test]
    public void Validate_AddImagesDTO_NoImages_ReturnsFailure()
    {
        // Arrange
        var dto = new AddImagesDTO { ItemId = 1, ImageBase64s = new List<string>() };

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeFalse();
    }

    #endregion

    #region Type without registered validator

    [Test]
    public void Validate_TypeWithNoRegisteredValidator_ReturnsSuccessByDefault()
    {
        // Arrange - EditedUserDTO has no registered validator
        var dto = new EditedUserDTO("Name", "pic");

        // Act
        var result = StaticValidators.Validate(dto);

        // Assert
        result.Success.Should().BeTrue();
    }

    #endregion
}
