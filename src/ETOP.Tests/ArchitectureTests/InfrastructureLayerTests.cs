using System.Reflection;
using ETOP.Application.Common.Interfaces;
using NetArchTest.Rules;
using Xunit;

namespace ETOP.Tests.ArchitectureTests;

public class InfrastructureLayerTests
{
    private static readonly Assembly InfrastructureAssembly = typeof(ETOP.Infrastructure.Persistence.ApplicationDbContext).Assembly;

    [Fact]
    public void Infrastructure_Should_NotDependOnAPI()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOn("ETOP.API")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Services_Should_ImplementApplicationInterfaces()
    {
        var serviceTypes = Types.InAssembly(InfrastructureAssembly)
            .That()
            .AreClasses()
            .And()
            .ArePublic()
            .And()
            .ResideInNamespace("ETOP.Infrastructure.Services")
            .GetTypes();

        foreach (var serviceType in serviceTypes)
        {
            var implementsApplicationInterface = serviceType.GetInterfaces()
                .Any(i => i.Namespace != null && i.Namespace.StartsWith("ETOP.Application"));
            Assert.True(implementsApplicationInterface, "Service " + serviceType.Name + " should implement an Application layer interface");
        }
    }

    [Fact]
    public void ApplicationDbContext_Should_ImplementIApplicationDbContext()
    {
        var dbContextType = typeof(ETOP.Infrastructure.Persistence.ApplicationDbContext);
        var implementsInterface = typeof(IApplicationDbContext).IsAssignableFrom(dbContextType);
        Assert.True(implementsInterface, "ApplicationDbContext should implement IApplicationDbContext");
    }
}
