using System;
using System.Collections.Generic;
using System.Text;

namespace CookApp.Domain.Entities;

/// <summary>
/// Избранный рецепт
/// </summary>
public class Favorite
{
    public Favorite(Guid userId, Guid recipeId)
    {
        UserId = userId;
        RecipeId = recipeId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Идентификатор пользователя , добавившего рецепт в избранное
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// Идентификатор рецепта 
    /// </summary>
    public Guid RecipeId { get; private set; }

    /// <summary>
    /// Дата и время добавления избранного
    /// </summary>
    public DateTimeOffset CreatedAt { get; private set; }
}
