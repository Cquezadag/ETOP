using ETOP.Domain.Common;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class GuardTests
{
    [Fact]
    public void NotNull_WithNull_ShouldThrow()
    {
        Action act = () => Guard.NotNull<string>(null!, "param");
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void NotNull_WithValue_ShouldNotThrow()
    {
        Action act = () => Guard.NotNull("value", "param");
        act.Should().NotThrow();
    }

    [Fact]
    public void NotNullOrEmpty_WithNull_ShouldThrow()
    {
        Action act = () => Guard.NotNullOrEmpty(null, "param");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void NotNullOrEmpty_WithEmpty_ShouldThrow()
    {
        Action act = () => Guard.NotNullOrEmpty("", "param");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void NotEmpty_WithEmptyGuid_ShouldThrow()
    {
        Action act = () => Guard.NotEmpty(Guid.Empty, "param");
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Positive_WithNegative_ShouldThrow()
    {
        Action act = () => Guard.Positive(-1, "param");
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void InRange_WithValueInRange_ShouldNotThrow()
    {
        Action act = () => Guard.InRange(5, 1, 10, "param");
        act.Should().NotThrow();
    }

    [Fact]
    public void InRange_WithValueOutOfRange_ShouldThrow()
    {
        Action act = () => Guard.InRange(15, 1, 10, "param");
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
