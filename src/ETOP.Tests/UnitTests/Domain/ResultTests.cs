using ETOP.Domain.Common;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class ResultTests
{
    [Fact]
    public void Result_Success_ShouldHaveValue()
    {
        var result = Result<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Result_Failure_ShouldHaveError()
    {
        var result = Result<int>.Failure("Something went wrong");

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().Contain("Something went wrong");
    }

    [Fact]
    public void Result_Match_ShouldCallCorrectBranch()
    {
        var successResult = Result<int>.Success(42);
        var failureResult = Result<int>.Failure("Error");

        var successOutput = successResult.Match(
            v => $"Value: {v}",
            errors => $"Errors: {string.Join(", ", errors)}");

        var failureOutput = failureResult.Match(
            v => $"Value: {v}",
            errors => $"Errors: {string.Join(", ", errors)}");

        successOutput.Should().Be("Value: 42");
        failureOutput.Should().Be("Errors: Error");
    }

    [Fact]
    public void Result_NoValue_Success_ShouldWork()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }
}
