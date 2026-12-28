namespace CookApp.Domain.Entities;

/// <summary>Строка состава рецепта с количеством одного продукта.</summary>
public sealed class RecipeIngredient
{
    private RecipeIngredient() { }

    /// <summary>Создаёт строку состава и проверяет диапазон и точность количества.</summary>
    internal RecipeIngredient(Guid recipeId, Product product, decimal quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quantity, 1_000_000m);
        if (decimal.Round(quantity, 3) != quantity)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "At most three decimal places are allowed.");
        }

        RecipeId = recipeId;
        Product = product;
        ProductId = product.Id;
        Quantity = quantity;
    }

    /// <summary>Идентификатор строки состава.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Идентификатор рецепта, в который входит продукт.</summary>
    public Guid RecipeId { get; private set; }

    /// <summary>Идентификатор продукта в справочнике.</summary>
    public Guid ProductId { get; private set; }

    /// <summary>Продукт, статус проверки которого учитывается при публикации рецепта.</summary>
    public Product Product { get; private set; } = null!;

    /// <summary>Количество продукта в базовых единицах на все исходные порции с точностью до трёх знаков после запятой.</summary>
    public decimal Quantity { get; private set; }
}
