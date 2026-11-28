namespace WardrobeManager.Shared.Enums;

/// <summary>
/// The seasons an item can be tagged with. The combined values exist only
/// because items used to carry a single season; new tags use the four base
/// seasons, and combined values expand to their parts.
/// </summary>
public static class SeasonValues
{
    public static readonly Season[] BaseSeasons =
        { Season.Fall, Season.Winter, Season.Spring, Season.Summer };

    public static bool IsBaseSeason(Season season) =>
        season is Season.Fall or Season.Winter or Season.Spring or Season.Summer;

    /// <summary>
    /// Expands a stored season into the base seasons it covers.
    /// None expands to nothing; a combined value expands to its two parts.
    /// </summary>
    public static IEnumerable<Season> Expand(Season season) =>
        season switch
        {
            Season.Fall => new[] { Season.Fall },
            Season.Winter => new[] { Season.Winter },
            Season.Spring => new[] { Season.Spring },
            Season.Summer => new[] { Season.Summer },
            Season.FallAndWinter => new[] { Season.Fall, Season.Winter },
            Season.WinterAndSpring => new[] { Season.Winter, Season.Spring },
            Season.SpringAndSummer => new[] { Season.Spring, Season.Summer },
            Season.SummerAndFall => new[] { Season.Summer, Season.Fall },
            _ => Array.Empty<Season>(),
        };
}
