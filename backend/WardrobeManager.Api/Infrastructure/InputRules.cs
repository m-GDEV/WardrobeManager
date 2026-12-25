using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace WardrobeManager.Api.Infrastructure;

/// <summary>
/// Copies the rules on request classes into the API description, which the app's checks are generated from.
/// .NET does this for some rules, but it leaves out the ones on records, blank text and email addresses.
/// One difference stays: at a length limit, the app counts an emoji as one character and the server as two or more.
/// </summary>
public static class InputRules
{
    // The same check as [EmailAddress]: one @ with something on both sides.
    public const string EmailPattern = @"^[^@\r\n]+@[^@\r\n]+$";
    public const string NotBlankPattern = @"\S";

    public static Task Describe(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken stop)
    {
        if (context.JsonPropertyInfo is not { } property) return Task.CompletedTask;

        // On a record, the rules are on the constructor's parameters instead of the properties.
        var rules = new[] { property.AttributeProvider, property.AssociatedParameter?.AttributeProvider }
            .OfType<ICustomAttributeProvider>()
            .SelectMany(provider => provider.GetCustomAttributes(typeof(ValidationAttribute), inherit: true))
            .Cast<ValidationAttribute>()
            .Distinct();

        // .NET may have filled this in already, in a way that ignores the other rules.
        schema.Pattern = null;

        var isText = schema.Type?.HasFlag(JsonSchemaType.String) == true;
        var isList = schema.Type?.HasFlag(JsonSchemaType.Array) == true;
        foreach (var rule in rules)
        {
            switch (rule)
            {
                case RequiredAttribute { AllowEmptyStrings: false }:
                    if (isText) AddPattern(schema, NotBlankPattern);
                    break;
                case MinLengthAttribute min when isList: schema.MinItems = min.Length; break;
                case MinLengthAttribute min: schema.MinLength = min.Length; break;
                case MaxLengthAttribute max when isList: schema.MaxItems = max.Length; break;
                case MaxLengthAttribute max: schema.MaxLength = max.Length; break;
                case RangeAttribute { Minimum: int min, Maximum: int max, MinimumIsExclusive: false, MaximumIsExclusive: false }:
                    schema.Minimum = min.ToString();
                    schema.Maximum = max.ToString();
                    break;
                case EmailAddressAttribute: AddPattern(schema, EmailPattern); break;
                // .NET lets empty text through and wants the whole text to match.
                case RegularExpressionAttribute regex: AddPattern(schema, $"^(?:{regex.Pattern})?$"); break;
                default:
                    throw new NotSupportedException(
                        $"The app can't check {rule.GetType().Name} on {property.DeclaringType.Name}.{property.Name}. Use a rule that InputRules supports, or add it there and to the tests in Rules/.");
            }
        }

        return Task.CompletedTask;
    }

    private static void AddPattern(OpenApiSchema schema, string pattern)
    {
        // An email address or a stricter pattern already refuses blank text.
        if (schema.Pattern is null or NotBlankPattern) schema.Pattern = pattern;
        else if (pattern != NotBlankPattern)
            throw new NotSupportedException($"Only one pattern fits in the API description, but there are two: {schema.Pattern} and {pattern}.");
    }
}
