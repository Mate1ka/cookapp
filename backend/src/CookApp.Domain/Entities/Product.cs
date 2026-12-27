namespace CookApp.Domain.Entities;

/// <summary>Единица измерения количества продукта в рецептах и вариантах покупки.</summary>
public enum BaseUnit
{
    /// <summary>Грамм.</summary>
    Gram,

    /// <summary>Миллилитр.</summary>
    Milliliter,

    /// <summary>Штука. В рецепте допустимы дробные количества.</summary>
    Piece
}

/// <summary>Статус проверки продукта в справочнике.</summary>
public enum ApprovalStatus
{
    /// <summary>Продукт ожидает проверки. Использовать его может только автор предложения в личных рецептах.</summary>
    Pending,

    /// <summary>Продукт одобрен для публикации в составе рецептов.</summary>
    Approved
}

/// <summary>Продукт из справочника ингредиентов.</summary>
public sealed class Product
{
    private Product(string name, BaseUnit baseUnit, Guid? proposedById)
    {
        if (!Enum.IsDefined(baseUnit))
        {
            throw new ArgumentOutOfRangeException(nameof(baseUnit));
        }

        Name = Guard.Required(name, 120);
        NormalizedName = Name.ToUpperInvariant();
        BaseUnit = baseUnit;
        ProposedById = proposedById;
        ApprovalStatus = proposedById.HasValue ? ApprovalStatus.Pending : ApprovalStatus.Approved;
    }

    /// <summary>Идентификатор продукта.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Название продукта для отображения в справочнике.</summary>
    public string Name { get; private set; }

    /// <summary>Название без пробелов по краям, приведённое к верхнему регистру для сравнения.</summary>
    public string NormalizedName { get; private set; }

    /// <summary>Базовая единица измерения продукта.</summary>
    public BaseUnit BaseUnit { get; private set; }

    /// <summary>Идентификатор автора предложения или <see langword="null"/>, если продукт создан сразу одобренным.</summary>
    public Guid? ProposedById { get; private set; }

    /// <summary>Текущий статус проверки продукта.</summary>
    public ApprovalStatus ApprovalStatus { get; private set; }

    /// <summary>Указывает, запрещено ли добавлять продукт в новые строки рецептов из-за архивации.</summary>
    public bool IsArchived { get; private set; }

    /// <summary>Создаёт продукт со статусом «На проверке» и запоминает автора предложения.</summary>
    public static Product Propose(string name, BaseUnit baseUnit, Guid proposedById) =>
        new(name, baseUnit, Guard.Id(proposedById));

    /// <summary>Создаёт одобренный продукт без привязки к предложению пользователя.</summary>
    public static Product CreateApproved(string name, BaseUnit baseUnit) => new(name, baseUnit, null);

    /// <summary>Разрешает публикацию рецептов с этим продуктом.</summary>
    public void Approve() => ApprovalStatus = ApprovalStatus.Approved;

    /// <summary>Убирает продукт из выбора для новых строк, сохраняя его в существующих рецептах.</summary>
    public void Archive() => IsArchived = true;

    /// <summary>Возвращает продукт из архива без изменения статуса проверки.</summary>
    public void Restore() => IsArchived = false;
}
