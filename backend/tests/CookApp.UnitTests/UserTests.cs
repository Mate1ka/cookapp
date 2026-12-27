using System.Text.Json;
using CookApp.Domain.Entities;

namespace CookApp.UnitTests;

public class UserTests
{
    [Fact]
    public void NewAccountIsAnUnblockedRegularUser()
    {
        var user = new User("anna@example.org", "hash", "Анна");
        Assert.Equal(UserRole.User, user.Role);
        Assert.False(user.IsBlocked);
        Assert.Throws<ArgumentException>(() => new User("anna@example.org", "hash", " "));
        Assert.Throws<ArgumentException>(() => new User("anna@example.org", "hash", new string('a', 101)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new User("anna@example.org", "hash", "Анна", (UserRole)99));
    }

    [Fact]
    public void AdministratorCannotBlockSelf()
    {
        var admin = new User("admin@example.org", "hash", "Администратор", UserRole.Admin);
        Assert.Throws<InvalidOperationException>(() => admin.Block(admin.Id));
        Assert.False(admin.IsBlocked);

        var user = new User("anna@example.org", "hash", "Анна");
        user.Block(admin.Id);
        Assert.True(user.IsBlocked);
        user.Unblock();
        Assert.False(user.IsBlocked);

    }

    [Fact]
    public void RefreshTokenExpiresAtBoundaryAndKeepsFirstRevocationTime()
    {
        var now = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.FromHours(3));
        var token = new RefreshToken(Guid.NewGuid(), "hash", now.AddDays(30));
        Assert.True(token.IsActiveAt(now));
        Assert.False(token.IsActiveAt(token.ExpiresAt));
        token.Revoke(now);
        token.Revoke(now.AddMinutes(1));
        Assert.False(token.IsActiveAt(now));
        Assert.Equal(now.ToUniversalTime(), token.RevokedAt);
        Assert.Equal(TimeSpan.Zero, token.RevokedAt?.Offset);
    }

    [Fact]
    public void AuditEntryRequiresJsonAndIdentifiesActorAndTarget()
    {
        var adminId = Guid.NewGuid();
        var recipeId = Guid.NewGuid();
        var entry = new AdminAuditLog(adminId, "Hide", "Recipe", recipeId, "{}");
        Assert.Equal(adminId, entry.AdminId);
        Assert.Equal(recipeId, entry.EntityId);
        Assert.Equal("{}", entry.DetailsJson);
        Assert.ThrowsAny<JsonException>(() => new AdminAuditLog(adminId, "Hide", "Recipe", recipeId, "{"));
    }
}
