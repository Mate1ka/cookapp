namespace CookApp.Domain.Entities;

/// <summary>Один шаг приготовления блюда.</summary>
public sealed class RecipeStep
{
    /// <summary>Создаёт шаг на указанной позиции и проверяет текст инструкции.</summary>
    internal RecipeStep(Guid recipeId, int position, string text)
    {
        RecipeId = recipeId;
        Position = position;
        Text = Guard.Required(text, 2000);
    }

    /// <summary>Идентификатор рецепта, к которому относится шаг.</summary>
    public Guid RecipeId { get; private set; }

    /// <summary>Порядковый номер шага в рецепте, начиная с единицы.</summary>
    public int Position { get; private set; }

    /// <summary>Инструкция по выполнению шага длиной до 2000 символов.</summary>
    public string Text { get; private set; }
}
