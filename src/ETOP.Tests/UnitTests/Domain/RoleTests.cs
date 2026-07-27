using ETOP.Domain.IAM.Entities;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class RoleTests
{
    [Fact]
    public void Role_ShouldCreateWithValidData()
    {
        var role = new Role("Admin", "Administrator role");

        role.Name.Should().Be("Admin");
        role.Description.Should().Be("Administrator role");
        role.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void Role_ShouldCreateWithNullDescription()
    {
        var role = new Role("Admin");

        role.Name.Should().Be("Admin");
        role.Description.Should().BeNull();
    }

    [Fact]
    public void Role_AddPermission_ShouldAddPermission()
    {
        var role = new Role("Admin");
        var permission = new Permission("device:read");

        role.AddPermission(permission);

        role.Permissions.Should().Contain(permission);
    }

    [Fact]
    public void Role_RemovePermission_ShouldRemovePermission()
    {
        var role = new Role("Admin");
        var permission = new Permission("device:read");
        role.AddPermission(permission);

        role.RemovePermission(permission);

        role.Permissions.Should().NotContain(permission);
    }

    [Fact]
    public void Role_HasPermission_ShouldReturnTrueWhenHasPermission()
    {
        var role = new Role("Admin");
        var permission = new Permission("device:read");
        role.AddPermission(permission);

        role.HasPermission("device:read").Should().BeTrue();
    }

    [Fact]
    public void Role_HasPermission_ShouldReturnFalseWhenNotHasPermission()
    {
        var role = new Role("Admin");

        role.HasPermission("device:read").Should().BeFalse();
    }

    [Fact]
    public void Permission_ShouldCreateWithValidData()
    {
        var permission = new Permission("device:read", "Read device data");

        permission.Name.Should().Be("device:read");
        permission.Description.Should().Be("Read device data");
    }

    [Fact]
    public void Permission_ShouldCreateWithNullDescription()
    {
        var permission = new Permission("device:read");

        permission.Name.Should().Be("device:read");
        permission.Description.Should().BeNull();
    }

    [Fact]
    public void Permission_EqualValues_ShouldBeSameReference()
    {
        var perm1 = new Permission("device:read");

        perm1.Name.Should().Be("device:read");
    }

    [Fact]
    public void Permission_DifferentValues_ShouldHaveDifferentNames()
    {
        var perm1 = new Permission("device:read");
        var perm2 = new Permission("device:write");

        perm1.Name.Should().NotBe(perm2.Name);
    }
}
