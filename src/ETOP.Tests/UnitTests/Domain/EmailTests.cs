using ETOP.Domain.IAM.ValueObjects;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class EmailTests
{
    [Fact]
    public void Email_ShouldCreateValidEmail()
    {
        var email = Email.Create("test@example.com");

        email.Value.Should().Be("test@example.com");
    }

    [Fact]
    public void Email_ShouldNormalizeToLowercase()
    {
        var email = Email.Create("TEST@EXAMPLE.COM");

        email.Value.Should().Be("test@example.com");
    }

    [Fact]
    public void Email_ShouldTrimWhitespace()
    {
        var email = Email.Create("  test@example.com  ");

        email.Value.Should().Be("test@example.com");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Email_ShouldThrowOnNullOrEmpty(string? value)
    {
        var act = () => Email.Create(value!);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("invalid@")]
    [InlineData("@invalid")]
    [InlineData("invalid.com")]
    public void Email_ShouldThrowOnInvalidFormat(string value)
    {
        var act = () => Email.Create(value);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Email_EqualValues_ShouldBeEqual()
    {
        var email1 = Email.Create("test@example.com");
        var email2 = Email.Create("test@example.com");

        email1.Should().Be(email2);
        email1.GetHashCode().Should().Be(email2.GetHashCode());
    }

    [Fact]
    public void Email_DifferentValues_ShouldNotBeEqual()
    {
        var email1 = Email.Create("test1@example.com");
        var email2 = Email.Create("test2@example.com");

        email1.Should().NotBe(email2);
    }

    [Fact]
    public void Email_ToString_ShouldReturnValue()
    {
        var email = Email.Create("test@example.com");

        email.ToString().Should().Be("test@example.com");
    }
}
