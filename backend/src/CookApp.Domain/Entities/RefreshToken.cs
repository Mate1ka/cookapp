namespace CookApp.Domain.Entities;

/// <summary>Сведения о токене обновления пользовательской сессии.</summary>
public sealed class RefreshToken
{
    /// <summary>Сохраняет хеш токена и срок его действия для указанного пользователя.</summary>
    public RefreshToken(Guid userId, string tokenHash, DateTimeOffset expiresAt)
    {
        UserId = Guard.Id(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        TokenHash = tokenHash;
        ExpiresAt = expiresAt.ToUniversalTime();
    }

    /// <summary>Идентификатор записи о токене обновления.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Идентификатор пользователя, которому выдан токен.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Хеш токена обновления. Исходное значение токена в сущности не хранится.</summary>
    public string TokenHash { get; private set; }

    /// <summary>Момент окончания срока действия токена в UTC.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Момент первого отзыва токена в UTC или <see langword="null"/>, если токен не отозван.</summary>
    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>Проверяет, что токен не отозван и указанный момент предшествует истечению срока действия.</summary>
    public bool IsActiveAt(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    /// <summary>Отзывает токен. Повторный вызов сохраняет время первого отзыва.</summary>
    public void Revoke(DateTimeOffset now) => RevokedAt ??= now.ToUniversalTime();
}
