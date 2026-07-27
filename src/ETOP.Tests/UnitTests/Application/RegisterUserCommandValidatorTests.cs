using ETOP.Application.IAM.Commands.RegisterUser;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Application;

public class RegisterUserCommandValidatorTests
{
    private readonly RegisterUserCommandValidator _validator = new();

    [Fact]
    public void Validator_ShouldPassWithValidData()
    {
        var command = new RegisterUserCommand
        {
            Email = "test@example.com",
            DisplayName = "Test User",
            Password = "Password123"
        };

        var result = _validator.Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("invalid@")]
    public void Validator_ShouldFailWithInvalidEmail(string email)
    {
        var command = new RegisterUserCommand
        {
            Email = email,
            DisplayName = "Test User",
            Password = "Password123"
        };

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a")]
    public void Validator_ShouldFailWithInvalidDisplayName(string displayName)
    {
        var command = new RegisterUserCommand
        {
            Email = "test@example.com",
            DisplayName = displayName,
            Password = "Password123"
        };

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "DisplayName");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("short")]
    [InlineData("nouppercase123")]
    [InlineData("NOLOWERCASE123")]
    [InlineData("NoNumbers")]
    public void Validator_ShouldFailWithInvalidPassword(string password)
    {
        var command = new RegisterUserCommand
        {
            Email = "test@example.com",
            DisplayName = "Test User",
            Password = password
        };

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password");
    }
}
