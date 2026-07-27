using ETOP.Domain.Common;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class EntityTests
{
    [Fact]
    public void Entity_ShouldHaveUniqueId()
    {
        var entity1 = new TestEntity();
        var entity2 = new TestEntity();

        entity1.Id.Should().NotBe(entity2.Id);
    }

    [Fact]
    public void Entity_ShouldHaveCreatedAt()
    {
        var entity = new TestEntity();

        entity.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Entity_EqualById_ShouldBeEqual()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id);
        var entity2 = new TestEntity(id);

        entity1.Should().Be(entity2);
    }

    [Fact]
    public void Entity_DifferentId_ShouldNotBeEqual()
    {
        var entity1 = new TestEntity();
        var entity2 = new TestEntity();

        entity1.Should().NotBe(entity2);
    }

    private class TestEntity : Entity
    {
        public TestEntity() { }
        public TestEntity(Guid id) : base(id) { }
    }
}
