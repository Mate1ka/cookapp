namespace CookApp.Domain.Entities;

/// <summary>Выбранный автором режим публикации рецепта.</summary>
public enum RecipeVisibility
{
    /// <summary>Личный рецепт, доступный только автору.</summary>
    Private,

    /// <summary>Автор опубликовал рецепт. Модератор может ограничить его видимость.</summary>
    Public
}

/// <summary>Ограничение видимости рецепта со стороны модератора.</summary>
public enum ModerationStatus
{
    /// <summary>Модератор не ограничивает видимость рецепта.</summary>
    Visible,

    /// <summary>Модератор скрыл рецепт и запретил его повторную публикацию до восстановления.</summary>
    Hidden
}

/// <summary>Рецепт с составом, шагами приготовления и правилами публикации.</summary>
public sealed class Recipe
{
    private List<RecipeIngredient> _ingredients = [];
    private List<RecipeStep> _steps = [];

    // При чтении из БД состав и шаги загружаются после создания рецепта.
    private Recipe() { }

    /// <summary>Создаёт личный рецепт как минимум с одним ингредиентом и одним шагом.</summary>
    public Recipe(Guid authorId, string title, int servings, IEnumerable<(Product Product, decimal Quantity)> ingredients,
        IEnumerable<string> steps, string? description = null, int? cookingTimeMinutes = null)
    {
        AuthorId = Guard.Id(authorId);
        Update(title, servings, ingredients, steps, description, cookingTimeMinutes);
        CreatedAt = UpdatedAt;
    }

    /// <summary>Идентификатор рецепта.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Идентификатор автора рецепта.</summary>
    public Guid AuthorId { get; private set; }

    /// <summary>Название рецепта длиной до 200 символов.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Необязательное описание рецепта длиной до 2000 символов.</summary>
    public string? Description { get; private set; }

    /// <summary>Исходное число порций, на которое рассчитаны количества ингредиентов, от 1 до 100.</summary>
    public int Servings { get; private set; }

    /// <summary>Время приготовления в минутах от 1 до 1440 или <see langword="null"/>, если автор его не указал.</summary>
    public int? CookingTimeMinutes { get; private set; }

    /// <summary>Путь к изображению обложки или <see langword="null"/>, если обложки нет.</summary>
    public string? CoverImagePath { get; private set; }

    /// <summary>Режим публикации, выбранный автором независимо от решения модератора.</summary>
    public RecipeVisibility Visibility { get; private set; } = RecipeVisibility.Private;

    /// <summary>Текущий статус модерации, который сохраняется при снятии рецепта с публикации.</summary>
    public ModerationStatus ModerationStatus { get; private set; } = ModerationStatus.Visible;

    /// <summary>Дата и время создания рецепта в UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Дата и время последнего изменения рецепта в UTC, включая публикацию и модерацию.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Состав на исходное число порций. Один продукт может встречаться в нескольких строках.</summary>
    public IReadOnlyList<RecipeIngredient> Ingredients => _ingredients.AsReadOnly();

    /// <summary>Шаги приготовления в порядке выполнения.</summary>
    public IReadOnlyList<RecipeStep> Steps => _steps.OrderBy(step => step.Position).ToList().AsReadOnly();

    /// <summary>Указывает, опубликован ли рецепт автором и доступен ли он всем с учётом модерации.</summary>
    public bool IsPubliclyVisible =>
        Visibility == RecipeVisibility.Public && ModerationStatus == ModerationStatus.Visible;

    /// <summary>Заменяет основные сведения, состав и шаги только после успешной проверки всех данных.</summary>
    public void Update(string title, int servings, IEnumerable<(Product Product, decimal Quantity)> ingredients,
        IEnumerable<string> steps, string? description = null, int? cookingTimeMinutes = null)
    {
        var newTitle = Guard.Required(title, 200);
        ArgumentOutOfRangeException.ThrowIfLessThan(servings, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(servings, 100);
        if (cookingTimeMinutes is < 1 or > 1440)
        {
            throw new ArgumentOutOfRangeException(nameof(cookingTimeMinutes));
        }

        if (description?.Length > 2000)
        {
            throw new ArgumentException("Description exceeds 2000 characters.", nameof(description));
        }

        var newIngredients = BuildIngredients(ingredients);
        ArgumentNullException.ThrowIfNull(steps);
        var newSteps = steps.Select((text, index) => new RecipeStep(Id, index + 1, text)).ToList();
        if (newSteps.Count == 0)
        {
            throw new ArgumentException("At least one step is required.", nameof(steps));
        }

        Title = newTitle;
        Servings = servings;
        Description = description;
        CookingTimeMinutes = cookingTimeMinutes;
        _ingredients = newIngredients;
        _steps = newSteps;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Задаёт путь к обложке. Значение <see langword="null"/> удаляет привязку к изображению.</summary>
    public void SetCover(string? path)
    {
        CoverImagePath = path is null ? null : Guard.Required(path);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Публикует рецепт, если все продукты одобрены и модератор не скрыл рецепт.</summary>
    public void Publish()
    {
        if (ModerationStatus == ModerationStatus.Hidden)
        {
            throw new InvalidOperationException("The recipe is hidden by a moderator.");
        }

        if (Ingredients.Any(i => i.Product.ApprovalStatus != ApprovalStatus.Approved))
        {
            throw new InvalidOperationException("All products must be approved before publication.");
        }

        Visibility = RecipeVisibility.Public;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Делает рецепт личным с сохранением ограничений модератора.</summary>
    public void Unpublish()
    {
        Visibility = RecipeVisibility.Private;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Скрывает опубликованный рецепт от всех, кроме автора.</summary>
    public void Hide()
    {
        if (Visibility != RecipeVisibility.Public)
        {
            throw new InvalidOperationException("Only a public recipe can be hidden.");
        }

        ModerationStatus = ModerationStatus.Hidden;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Снимает ограничение модератора, сохраняя выбранный автором режим публикации.</summary>
    public void Restore()
    {
        if (ModerationStatus != ModerationStatus.Hidden)
        {
            throw new InvalidOperationException("Only a hidden recipe can be restored.");
        }

        ModerationStatus = ModerationStatus.Visible;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private List<RecipeIngredient> BuildIngredients(IEnumerable<(Product Product, decimal Quantity)> ingredients)
    {
        ArgumentNullException.ThrowIfNull(ingredients);
        var result = new List<RecipeIngredient>();
        var existingRows = Ingredients.CountBy(i => i.ProductId).ToDictionary();
        foreach (var (product, quantity) in ingredients)
        {
            ArgumentNullException.ThrowIfNull(product);
            if (product.ApprovalStatus != ApprovalStatus.Approved &&
                (product.ProposedById != AuthorId || Visibility == RecipeVisibility.Public))
            {
                throw new InvalidOperationException("Pending products are restricted to their proposer's private recipes.");
            }

            if (product.IsArchived)
            {
                if (existingRows.GetValueOrDefault(product.Id) == 0)
                {
                    throw new InvalidOperationException("Cannot add a new row for an archived product.");
                }

                existingRows[product.Id]--;
            }

            result.Add(new RecipeIngredient(Id, product, quantity));
        }

        if (result.Count == 0)
        {
            throw new ArgumentException("At least one ingredient is required.", nameof(ingredients));
        }

        return result;
    }
}
