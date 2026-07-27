using System.Reflection;
using ETOP.Domain.Common;
using NetArchTest.Rules;
using Xunit;

namespace ETOP.Tests.ArchitectureTests;

public class DomainLayerTests
{
    private static readonly Assembly DomainAssembly = typeof(Entity).Assembly;

    [Fact]
    public void Domain_Should_NotDependOnApplication()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("ETOP.Application")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Domain_Should_NotDependOnInfrastructure()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("ETOP.Infrastructure")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Domain_Should_NotDependOnAPI()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("ETOP.API")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Domain_Should_NotDependOnMediatR()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("MediatR")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Domain_Should_NotDependOnAutoMapper()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("AutoMapper")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Domain_Should_NotDependOnEntityFramework()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void DomainEntities_Should_InheritFromEntityOrAggregateRoot()
    {
        var entityTypes = Types.InAssembly(DomainAssembly)
            .That()
            .AreClasses()
            .And()
            .Inherit(typeof(Entity))
            .Or()
            .Inherit(typeof(AuditableEntity))
            .Or()
            .Inherit(typeof(AggregateRoot))
            .GetTypes()
            .ToList();

        Assert.True(entityTypes.Count > 0, "Should have entities inheriting from Domain base types");

        foreach (var entityType in entityTypes)
        {
            var entityBaseTypes = new[] { typeof(Entity), typeof(AuditableEntity), typeof(AggregateRoot) };
            var inheritsFromEntityBase = entityBaseTypes.Any(baseType =>
                baseType.IsAssignableFrom(entityType) && entityType != baseType);
            Assert.True(inheritsFromEntityBase, "Entity " + entityType.Name + " should inherit from Entity, AuditableEntity, or AggregateRoot");
        }
    }

    [Fact]
    public void DomainEvents_Should_InheritFromDomainEvent()
    {
        var eventTypes = Types.InAssembly(DomainAssembly)
            .That()
            .AreClasses()
            .And()
            .ResideInNamespaceContaining("Events")
            .GetTypes();

        foreach (var eventType in eventTypes)
        {
            var inheritsFromDomainEvent = eventType.BaseType == typeof(DomainEvent);
            Assert.True(inheritsFromDomainEvent, "Event " + eventType.Name + " should inherit from DomainEvent");
        }
    }

    [Fact]
    public void ValueObjects_Should_InheritFromValueObject()
    {
        var valueObjectTypes = Types.InAssembly(DomainAssembly)
            .That()
            .AreClasses()
            .And()
            .ResideInNamespaceContaining("ValueObjects")
            .GetTypes();

        foreach (var voType in valueObjectTypes)
        {
            var inheritsFromValueObject = voType.BaseType == typeof(ValueObject);
            Assert.True(inheritsFromValueObject, "ValueObject " + voType.Name + " should inherit from ValueObject");
        }
    }
}
