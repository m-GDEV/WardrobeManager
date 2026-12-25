using System.ComponentModel.DataAnnotations;

namespace WardrobeManager.Api.Tests.Rules;

public enum ExampleChoice { First, SecondOne }

/// <summary>One of every kind of rule that the app and the server both check.</summary>
public record ExampleRequest(
    [Required] string Required,
    [Required, MinLength(3), MaxLength(5)] string Length,
    [Required, EmailAddress] string Email,
    [System.ComponentModel.DataAnnotations.Range(1, 10)] int Number,
    ExampleChoice Choice,
    [MinLength(1), MaxLength(2)] int[] List,
    [RegularExpression("#[0-9a-f]{6}")] string? Pattern,
    [MaxLength(5)] string? Optional);
