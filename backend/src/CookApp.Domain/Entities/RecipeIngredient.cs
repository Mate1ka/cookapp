namespace CookApp.Domain.Entities;

public sealed class RecipeIngredient
{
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

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid RecipeId { get; private set; }
    public Guid ProductId { get; private set; }
    public Product Product { get; private set; }
    public decimal Quantity { get; private set; }
}
