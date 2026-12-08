using FluentAssertions;
using WardrobeManager.Shared;

namespace WardrobeManager.Shared.Tests;

public class AppVersionTests
{
    [Test]
    public void Matches_WhenVersionsAreIdentical_ReturnsTrue()
    {
        AppVersion.Matches("v0.1.2", "v0.1.2").Should().BeTrue();
    }

    [Test]
    public void Matches_WhenServerVersionHasLeadingVAndWhitespace_ReturnsTrue()
    {
        AppVersion.Matches("0.1.2", "  v0.1.2 ").Should().BeTrue();
    }

    [Test]
    public void Matches_WhenVersionsDiffer_ReturnsFalse()
    {
        AppVersion.Matches("v0.1.2", "v0.1.1").Should().BeFalse();
    }

    [Test]
    public void Matches_WhenVersionsDifferOnlyByBuildMetadata_ReturnsTrue()
    {
        AppVersion.Matches("v0.1.2+aaa", "0.1.2+bbb").Should().BeTrue();
    }

    [Test]
    public void Matches_WhenServerVersionIsUnknown_ReturnsTrue()
    {
        AppVersion.Matches("v0.1.2", null).Should().BeTrue();
        AppVersion.Matches("v0.1.2", "  ").Should().BeTrue();
    }
}
