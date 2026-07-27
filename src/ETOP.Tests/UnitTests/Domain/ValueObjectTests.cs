using ETOP.Domain.Common;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class ValueObjectTests
{
    [Fact]
    public void ValueObject_SameComponents_ShouldBeEqual()
    {
        var vo1 = new TestValueObject("A", 1);
        var vo2 = new TestValueObject("A", 1);

        vo1.Should().Be(vo2);
    }

    [Fact]
    public void ValueObject_DifferentComponents_ShouldNotBeEqual()
    {
        var vo1 = new TestValueObject("A", 1);
        var vo2 = new TestValueObject("B", 2);

        vo1.Should().NotBe(vo2);
    }

    [Fact]
    public void ValueObject_OperatorEquals_ShouldWork()
    {
        var vo1 = new TestValueObject("A", 1);
        var vo2 = new TestValueObject("A", 1);

        (vo1 == vo2).Should().BeTrue();
    }

    [Fact]
    public void ValueObject_OperatorNotEquals_ShouldWork()
    {
        var vo1 = new TestValueObject("A", 1);
        var vo2 = new TestValueObject("B", 2);

        (vo1 != vo2).Should().BeTrue();
    }

    private class TestValueObject : ValueObject
    {
        public string Name { get; }
        public int Value { get; }

        public TestValueObject(string name, int value)
        {
            Name = name;
            Value = value;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Name;
            yield return Value;
        }
    }
}
