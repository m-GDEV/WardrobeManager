using FluentAssertions;
using WardrobeManager.Shared.Enums;

namespace WardrobeManager.Shared.Tests.Enums;

public class SeasonValuesTests
{
    [Test]
    public void Expand_None_ExpandsToNothing()
    {
        SeasonValues.Expand(Season.None).Should().BeEmpty();
    }

    [Test]
    public void Expand_SingleSeason_ExpandsToItself()
    {
        SeasonValues.Expand(Season.Fall).Should().Equal(Season.Fall);
        SeasonValues.Expand(Season.Winter).Should().Equal(Season.Winter);
        SeasonValues.Expand(Season.Spring).Should().Equal(Season.Spring);
        SeasonValues.Expand(Season.Summer).Should().Equal(Season.Summer);
    }

    [Test]
    public void Expand_CombinedSeason_ExpandsToBothParts()
    {
        SeasonValues.Expand(Season.FallAndWinter).Should().Equal(Season.Fall, Season.Winter);
        SeasonValues.Expand(Season.WinterAndSpring).Should().Equal(Season.Winter, Season.Spring);
        SeasonValues.Expand(Season.SpringAndSummer).Should().Equal(Season.Spring, Season.Summer);
        SeasonValues.Expand(Season.SummerAndFall).Should().Equal(Season.Summer, Season.Fall);
    }

    [Test]
    public void BaseSeasons_ContainsOnlyTheFourSeasons()
    {
        SeasonValues.BaseSeasons.Should().Equal(
            Season.Fall, Season.Winter, Season.Spring, Season.Summer);
    }

    [Test]
    public void IsBaseSeason_OnlyTrueForTheFourSeasons()
    {
        SeasonValues.IsBaseSeason(Season.Fall).Should().BeTrue();
        SeasonValues.IsBaseSeason(Season.Winter).Should().BeTrue();
        SeasonValues.IsBaseSeason(Season.Spring).Should().BeTrue();
        SeasonValues.IsBaseSeason(Season.Summer).Should().BeTrue();
        SeasonValues.IsBaseSeason(Season.None).Should().BeFalse();
        SeasonValues.IsBaseSeason(Season.FallAndWinter).Should().BeFalse();
        SeasonValues.IsBaseSeason(Season.SummerAndFall).Should().BeFalse();
    }
}
