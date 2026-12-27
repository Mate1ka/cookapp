namespace CookApp.Domain.Entities;

public enum RecipeVisibility
{
    Private,
    Public
}

public enum ModerationStatus
{
    Visible,
    Hidden
}

public sealed class Recipe
{
    public Recipe(Guid authorId, string title, int servings, IEnumerable<(Product Product, decimal Quantity)> ingredients,
        IEnumerable<string> steps, string? description = null, int? cookingTimeMinutes = null)
    {
        AuthorId = Guard.Id(authorId);
        Update(title, servings, ingredients, steps, description, cookingTimeMinutes);
        CreatedAt = UpdatedAt;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int Servings { get; private set; }
    public int? CookingTimeMinutes { get; private set; }
    public string? CoverImagePath { get; private set; }
    public RecipeVisibility Visibility { get; private set; } = RecipeVisibility.Private;
    public ModerationStatus ModerationStatus { get; private set; } = ModerationStatus.Visible;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyList<RecipeIngredient> Ingredients { get; private set; } = [];
    public IReadOnlyList<RecipeStep> Steps { get; private set; } = [];

    public bool IsPubliclyVisible =>
        Visibility == RecipeVisibility.Public && ModerationStatus == ModerationStatus.Visible;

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

        // Validate the entire replacement before changing the saved recipe.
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
        Ingredients = newIngredients.AsReadOnly();
        Steps = newSteps.AsReadOnly();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetCover(string? path)
    {
        CoverImagePath = path is null ? null : Guard.Required(path);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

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

    public void Unpublish()
    {
        Visibility = RecipeVisibility.Private;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Hide()
    {
        if (Visibility != RecipeVisibility.Public)
        {
            throw new InvalidOperationException("Only a public recipe can be hidden.");
        }

        ModerationStatus = ModerationStatus.Hidden;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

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
