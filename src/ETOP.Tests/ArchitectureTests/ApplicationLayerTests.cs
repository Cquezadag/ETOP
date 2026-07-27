using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace ETOP.Tests.ArchitectureTests;

public class ApplicationLayerTests
{
    private static readonly Assembly ApplicationAssembly = typeof(ETOP.Application.Common.Interfaces.IApplicationDbContext).Assembly;

    [Fact]
    public void Application_Should_NotDependOnInfrastructure()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOn("ETOP.Infrastructure")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Application_Should_NotDependOnAPI()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOn("ETOP.API")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void CommandHandlers_Should_Implement_IRequestHandler()
    {
        var commandHandlerTypes = Types.InAssembly(ApplicationAssembly)
            .That()
            .AreClasses()
            .And()
            .HaveNameEndingWith("Handler")
            .And()
            .ResideInNamespaceContaining("Commands")
            .GetTypes();

        foreach (var handlerType in commandHandlerTypes)
        {
            var implementsRequestHandler = handlerType.GetInterfaces()
                .Any(i => i.IsGenericType &&
                          (i.GetGenericTypeDefinition().FullName ?? string.Empty).StartsWith("MediatR.IRequestHandler"));
            Assert.True(implementsRequestHandler, "Command handler " + handlerType.Name + " should implement IRequestHandler");
        }
    }

    [Fact]
    public void QueryHandlers_Should_Implement_IRequestHandler()
    {
        var queryHandlerTypes = Types.InAssembly(ApplicationAssembly)
            .That()
            .AreClasses()
            .And()
            .HaveNameEndingWith("Handler")
            .And()
            .ResideInNamespaceContaining("Queries")
            .GetTypes();

        foreach (var handlerType in queryHandlerTypes)
        {
            var implementsRequestHandler = handlerType.GetInterfaces()
                .Any(i => i.IsGenericType &&
                          (i.GetGenericTypeDefinition().FullName ?? string.Empty).StartsWith("MediatR.IRequestHandler"));
            Assert.True(implementsRequestHandler, "Query handler " + handlerType.Name + " should implement IRequestHandler");
        }
    }

    [Fact]
    public void AllIRequestHandlerImplementations_Should_ResideInCorrectNamespaces()
    {
        var handlerTypes = ApplicationAssembly.GetTypes()
            .Where(t => t.IsClass && t.GetInterfaces()
                .Any(i => i.IsGenericType &&
                          (i.GetGenericTypeDefinition().FullName ?? string.Empty).StartsWith("MediatR.IRequestHandler")))
            .ToList();

        foreach (var handlerType in handlerTypes)
        {
            var ns = handlerType.Namespace ?? string.Empty;
            var isInCorrectNamespace = ns.Contains("Commands") || ns.Contains("Queries");
            Assert.True(isInCorrectNamespace, "Handler " + handlerType.Name + " should reside in a Commands or Queries namespace, but was in " + ns);
        }
    }
}
