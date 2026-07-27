using ETOP.Infrastructure.Services;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Infrastructure;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void HashPassword_ShouldReturnHashedPassword()
    {
        var password = "MySecurePassword123";

        var hash = _hasher.HashPassword(password);

        hash.Should().NotBeNullOrEmpty();
        hash.Should().NotBe(password);
        hash.Should().Contain(".");
    }

    [Fact]
    public void VerifyPassword_ShouldReturnTrueForCorrectPassword()
    {
        var password = "MySecurePassword123";
        var hash = _hasher.HashPassword(password);

        var result = _hasher.VerifyPassword(password, hash);

        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_ShouldReturnFalseForIncorrectPassword()
    {
        var password = "MySecurePassword123";
        var hash = _hasher.HashPassword(password);

        var result = _hasher.VerifyPassword("WrongPassword", hash);

        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_ShouldReturnFalseForInvalidFormat()
    {
        var result = _hasher.VerifyPassword("password", "invalid_hash");

        result.Should().BeFalse();
    }

    [Fact]
    public void HashPassword_ShouldGenerateDifferentHashesForSamePassword()
    {
        var password = "MySecurePassword123";

        var hash1 = _hasher.HashPassword(password);
        var hash2 = _hasher.HashPassword(password);

        hash1.Should().NotBe(hash2);
    }
}
