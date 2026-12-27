namespace CookApp.Domain.Entities;

public enum UserRole
{
    User,
    Admin
}

public sealed class User
{
    public User(string email, string passwordHash, string displayName, UserRole role = UserRole.User)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        Email = Guard.Required(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
        DisplayName = Guard.Required(displayName, 100);
        Role = role;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string DisplayName { get; private set; }
    public UserRole Role { get; private set; }
    public bool IsBlocked { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;

    public void Block(Guid adminId)
    {
        if (Guard.Id(adminId) == Id)
        {
            throw new InvalidOperationException("Administrators cannot block themselves.");
        }

        IsBlocked = true;
    }

    public void Unblock() => IsBlocked = false;
}
