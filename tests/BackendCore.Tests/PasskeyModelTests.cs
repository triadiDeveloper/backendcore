using BackendCore.Infrastructure.Identity;
using BackendCore.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace BackendCore.Tests;

public sealed class PasskeyModelTests
{
    [Fact]
    public void Native_identity_schema_contains_framework_passkey_store()
    {
        using var context = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=true;Encrypt=true").Options);
        Assert.Contains(context.Model.GetEntityTypes(), entity => entity.GetTableName() == "AspNetUserPasskeys" && entity.GetSchema() == "Identity");
    }

    [Fact]
    public void Device_and_challenge_tables_have_composite_session_scope_and_no_biometrics()
    {
        using var context = new SecurityDbContext(new DbContextOptionsBuilder<SecurityDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=true;Encrypt=true").Options);
        var device = context.Model.FindEntityType(typeof(BoundDevice))!;
        Assert.Contains(device.GetForeignKeys(), fk => fk.Properties.Select(p => p.Name).SequenceEqual(new[] { "TenantId", "UserId", "SessionId" }));
        Assert.True(device.FindProperty("RowVersion")!.IsConcurrencyToken);
        Assert.DoesNotContain(device.GetProperties(), p => p.Name.Contains("Biometric", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Audit", context.Model.FindEntityType(typeof(FactorSecurityEvent))!.GetSchema());
    }
}
