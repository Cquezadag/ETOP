using ETOP.Domain.IAM.Entities;
using ETOP.Domain.IAM.Enums;
using ETOP.Domain.IAM.ValueObjects;
using FluentAssertions;
using Xunit;

namespace ETOP.Tests.UnitTests.Domain;

public class UserTests
{
    private static User CreateUser(string email = "test@example.com")
    {
        var emailVo = Email.Create(email);
        var passwordHash = PasswordHash.Create("hashed_password");
        return new User(emailVo, "Test User", passwordHash);
    }

    [Fact]
    public void User_ShouldCreateWithValidData()
    {
        var user = CreateUser();

        user.Email.Value.Should().Be("test@example.com");
        user.DisplayName.Should().Be("Test User");
        user.Status.Should().Be(UserStatus.PendingActivation);
        user.MfaEnabled.Should().BeFalse();
        user.Id.Should().NotBeEmpty();
        user.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void User_Activate_ShouldSetStatusToActive()
    {
        var user = CreateUser();

        user.Activate();

        user.Status.Should().Be(UserStatus.Active);
    }

    [Fact]
    public void User_Deactivate_ShouldSetStatusToInactive()
    {
        var user = CreateUser();
        user.Activate();

        user.Deactivate();

        user.Status.Should().Be(UserStatus.Inactive);
    }

    [Fact]
    public void User_Suspend_ShouldSetStatusToSuspended()
    {
        var user = CreateUser();
        user.Activate();

        user.Suspend();

        user.Status.Should().Be(UserStatus.Suspended);
    }

    [Fact]
    public void User_AddRole_ShouldAddRole()
    {
        var user = CreateUser();
        var role = new Role("Admin");

        user.AddRole(role);

        user.Roles.Should().Contain(role);
    }

    [Fact]
    public void User_RemoveRole_ShouldRemoveRole()
    {
        var user = CreateUser();
        var role = new Role("Admin");
        user.AddRole(role);

        user.RemoveRole(role);

        user.Roles.Should().NotContain(role);
    }

    [Fact]
    public void User_HasRole_ShouldReturnTrueWhenHasRole()
    {
        var user = CreateUser();
        var role = new Role("Admin");
        user.AddRole(role);

        user.HasRole("Admin").Should().BeTrue();
    }

    [Fact]
    public void User_HasRole_ShouldReturnFalseWhenNotHasRole()
    {
        var user = CreateUser();

        user.HasRole("Admin").Should().BeFalse();
    }

    [Fact]
    public void User_HasPermission_ShouldReturnTrueWhenRoleHasPermission()
    {
        var user = CreateUser();
        var role = new Role("Admin");
        var permission = new Permission("device:read");
        role.AddPermission(permission);
        user.AddRole(role);

        user.HasPermission("device:read").Should().BeTrue();
    }

    [Fact]
    public void User_UpdatePassword_ShouldUpdatePasswordHash()
    {
        var user = CreateUser();
        var newHash = PasswordHash.Create("new_hash");

        user.UpdatePassword(newHash);

        user.PasswordHash.Hash.Should().Be("new_hash");
    }

    [Fact]
    public void User_RecordLogin_ShouldSetLastLoginAt()
    {
        var user = CreateUser();

        user.RecordLogin();

        user.LastLoginAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }
}
