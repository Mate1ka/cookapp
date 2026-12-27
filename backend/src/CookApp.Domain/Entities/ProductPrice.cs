namespace CookApp.Domain.Entities;

public sealed class ProductPrice
{
    public ProductPrice(Guid productId, string source, string sourceItem, string city, DateOnly period,
        string unit, decimal unitQuantity, decimal price, DateTimeOffset importedAt)
    {
        ProductId = Guard.Id(productId);
        Source = Guard.Required(source);
        SourceItem = Guard.Required(sourceItem);
        City = Guard.Required(city);
        Period = period;
        Unit = Guard.Required(unit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitQuantity);
        UnitQuantity = unitQuantity;
        Price = ValidatePrice(price);
        ImportedAt = importedAt.ToUniversalTime();
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProductId { get; private set; }
    public string Source { get; private set; }
    public string SourceItem { get; private set; }
    public string City { get; private set; }
    public DateOnly Period { get; private set; }
    public string Unit { get; private set; }
    public decimal UnitQuantity { get; private set; }
    public decimal Price { get; private set; }
    public decimal? AdjustedPrice { get; private set; }
    public DateTimeOffset ImportedAt { get; private set; }

    public void AdjustPrice(decimal? price) =>
        AdjustedPrice = price.HasValue ? ValidatePrice(price.Value) : null;

    private static decimal ValidatePrice(decimal price)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        if (price >= 1_000_000_000_000m || decimal.Round(price, 6) != price)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Price must fit numeric(18,6).");
        }

        return price;
    }
}
