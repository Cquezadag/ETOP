using System.Security.Cryptography;
using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Domain.IAM.Entities;
using ETOP.Domain.IAM.Enums;
using ETOP.Domain.IAM.ValueObjects;
using ETOP.Domain.Organizations.Entities;
using ETOP.Domain.Organizations.Enums;
using ETOP.Domain.Organizations.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace ETOP.Infrastructure.Persistence;

public static class SeedData
{
    public static void Initialize(ApplicationDbContext context)
    {
        if (!context.Set<Role>().Any())
        {
            SeedPermissions(context);
            SeedRoles(context);
            SeedDefaultOrganization(context);
            SeedDeviceTypes(context);
        }

        SeedAdminUser(context);
    }

    private static void SeedPermissions(ApplicationDbContext context)
    {
        var permissions = new List<Permission>
        {
            new("platform:admin", "Full platform administration"),
            new("org:read", "Read organization"),
            new("org:update", "Update organization"),
            new("org:delete", "Delete organization"),
            new("tenant:read", "Read tenants"),
            new("tenant:create", "Create tenants"),
            new("tenant:update", "Update tenants"),
            new("tenant:delete", "Delete tenants"),
            new("user:read", "Read users"),
            new("user:create", "Create users"),
            new("user:update", "Update users"),
            new("user:delete", "Delete users"),
            new("role:read", "Read roles"),
            new("role:create", "Create roles"),
            new("role:update", "Update roles"),
            new("role:delete", "Delete roles"),
            new("device:read", "Read devices"),
            new("device:create", "Register devices"),
            new("device:update", "Update devices"),
            new("device:delete", "Decommission devices"),
            new("device:command", "Execute device commands"),
            new("alarm:read", "Read alarms"),
            new("alarm:acknowledge", "Acknowledge alarms"),
            new("alarm:resolve", "Resolve alarms"),
            new("telemetry:read", "Read telemetry data"),
            new("telemetry:ingest", "Ingest telemetry data"),
            new("workflow:read", "Read workflows"),
            new("workflow:create", "Create workflows"),
            new("workflow:execute", "Execute workflows"),
            new("report:read", "Read reports"),
            new("report:create", "Create reports"),
            new("config:read", "Read configuration"),
            new("config:update", "Update configuration"),
        };

        foreach (var permission in permissions)
        {
            context.Set<Permission>().Add(permission);
        }

        context.SaveChanges();
    }

    private static void SeedRoles(ApplicationDbContext context)
    {
        var allPermissions = context.Set<Permission>().ToList();

        var adminRole = new Role("Admin", "Full platform administrator");
        foreach (var permission in allPermissions)
        {
            adminRole.AddPermission(permission);
        }

        var operatorRole = new Role("Operator", "NOC operator with device and alarm access");
        var operatorPermissions = allPermissions.Where(p =>
            p.Name.StartsWith("device:") ||
            p.Name.StartsWith("alarm:") ||
            p.Name.StartsWith("telemetry:") ||
            p.Name.StartsWith("workflow:") ||
            p.Name == "org:read" ||
            p.Name == "tenant:read" ||
            p.Name == "user:read").ToList();
        foreach (var permission in operatorPermissions)
        {
            operatorRole.AddPermission(permission);
        }

        var viewerRole = new Role("Viewer", "Read-only access");
        var viewerPermissions = allPermissions.Where(p =>
            p.Name.EndsWith(":read")).ToList();
        foreach (var permission in viewerPermissions)
        {
            viewerRole.AddPermission(permission);
        }

        context.Set<Role>().AddRange(adminRole, operatorRole, viewerRole);
        context.SaveChanges();
    }

    private static void SeedDefaultOrganization(ApplicationDbContext context)
    {
        var slug = Slug.Create("default");
        var defaultOrg = new Organization("Default Organization", slug, SubscriptionPlan.Enterprise);
        context.Set<Organization>().Add(defaultOrg);
        context.SaveChanges();
    }

    private static void SeedDeviceTypes(ApplicationDbContext context)
    {
        if (context.Set<DeviceType>().Any())
            return;

        var isatPhoneCapabilities = new DeviceCapabilities(
            supportsAT: true,
            supportsGPS: true,
            supportsSMS: true,
            supportsVoice: true,
            supportsTelemetry: true);

        var isatPhoneType = new DeviceType(
            "isatphone-pro",
            "IsatPhone Pro",
            "Inmarsat",
            "Inmarsat IsatPhone Pro satellite phone",
            isatPhoneCapabilities);

        var isatDockCapabilities = new DeviceCapabilities(
            supportsAT: true,
            supportsGPS: true,
            supportsSMS: true,
            supportsVoice: true,
            supportsRecording: true,
            supportsTelemetry: true,
            supportsFirmwareUpdate: true);

        var isatDockType = new DeviceType(
            "isatdock-100",
            "IsatDock 100",
            "Inmarsat",
            "Inmarsat IsatDock fixed installation terminal",
            isatDockCapabilities);

        context.Set<DeviceType>().AddRange(isatPhoneType, isatDockType);
        context.SaveChanges();
    }

    private static void SeedAdminUser(ApplicationDbContext context)
    {
        if (context.Set<User>().Any())
            return;

        var adminRole = context.Set<Role>().FirstOrDefault(r => r.Name == "Admin");
        if (adminRole == null)
            return;

        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2("Admin123!", salt, 100000, HashAlgorithmName.SHA256, 32);
        var passwordHash = PasswordHash.Create($"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}");

        var email = Email.Create("admin@etop.local");
        var adminUser = new User(email, "Admin", passwordHash);
        adminUser.Activate();
        adminUser.AddRole(adminRole);

        context.Set<User>().Add(adminUser);
        context.SaveChanges();
    }
}
