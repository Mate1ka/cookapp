namespace CookApp.Domain.Entities;

/// <summary>Ссылка на рецепт в избранном пользователя.</summary>
public sealed class Favorite
{
    /// <summary>Добавляет в избранное чужой рецепт, доступный всем на момент добавления.</summary>
    public Favorite(Guid userId, Recipe recipe, DateTimeOffset createdAt)
    {
        UserId = Guard.Id(userId);
        ArgumentNullException.ThrowIfNull(recipe);

        if (recipe.AuthorId == userId)
        {
            throw new InvalidOperationException("Cannot add your own recipe to favorites.");
        }

        if (!recipe.IsPubliclyVisible)
        {
            throw new InvalidOperationException("Only publicly visible recipes can be added to favorites.");
        }

        RecipeId = recipe.Id;
        CreatedAt = createdAt.ToUniversalTime();
    }

    /// <summary>Идентификатор пользователя, добавившего рецепт в избранное.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Идентификатор сохранённого рецепта.</summary>
    public Guid RecipeId { get; private set; }

    /// <summary>Дата и время добавления рецепта в избранное в UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; }
}
