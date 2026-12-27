namespace CookApp.Domain.Entities;

/// <summary>Роль пользователя, определяющая его права в приложении.</summary>
public enum UserRole
{
    /// <summary>Обычный пользователь.</summary>
    User,

    /// <summary>Администратор справочника, рецептов и учётных записей.</summary>
    Admin
}

/// <summary>Учётная запись пользователя приложения.</summary>
public sealed class User
{
    /// <summary>Создаёт учётную запись с указанной ролью. По умолчанию назначает роль обычного пользователя.</summary>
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

    /// <summary>Идентификатор пользователя.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Адрес электронной почты для входа в приложение.</summary>
    public string Email { get; private set; }

    /// <summary>Хеш пароля пользователя.</summary>
    public string PasswordHash { get; private set; }

    /// <summary>Отображаемое имя пользователя длиной до 100 символов.</summary>
    public string DisplayName { get; private set; }

    /// <summary>Роль пользователя в приложении.</summary>
    public UserRole Role { get; private set; }

    /// <summary>Указывает, заблокирован ли доступ к учётной записи.</summary>
    public bool IsBlocked { get; private set; }

    /// <summary>Дата и время создания учётной записи в UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;

    /// <summary>Блокирует учётную запись. Администратор не может заблокировать самого себя.</summary>
    public void Block(Guid adminId)
    {
        if (Guard.Id(adminId) == Id)
        {
            throw new InvalidOperationException("Administrators cannot block themselves.");
        }

        IsBlocked = true;
    }

    /// <summary>Снимает блокировку учётной записи.</summary>
    public void Unblock() => IsBlocked = false;
}

