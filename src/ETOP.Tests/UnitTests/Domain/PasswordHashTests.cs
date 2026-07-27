using ETOP.Domain.IAM.ValueObjects;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class PasswordHashTests
{
    [Fact]
    public void PasswordHash_ShouldCreateValidHash()
    {
        var hash = PasswordHash.Create("hashed_password");

        hash.Hash.Should().Be("hashed_password");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void PasswordHash_ShouldThrowOnNullOrEmpty(string? value)
    {
        var act = () => PasswordHash.Create(value!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void PasswordHash_EqualValues_ShouldBeEqual()
    {
        var hash1 = PasswordHash.Create("same_hash");
        var hash2 = PasswordHash.Create("same_hash");

        hash1.Should().Be(hash2);
    }

    [Fact]
    public void PasswordHash_DifferentValues_ShouldNotBeEqual()
    {
        var hash1 = PasswordHash.Create("hash1");
        var hash2 = PasswordHash.Create("hash2");

        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void PasswordHash_ToString_ShouldReturnRedacted()
    {
        var hash = PasswordHash.Create("secret_hash");

        hash.ToString().Should().Be("[REDACTED]");
    }
}
