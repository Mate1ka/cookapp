namespace CookApp.Domain.Entities;

/// <summary>Средняя цена продукта в конкретном городе за период наблюдения.</summary>
public sealed class ProductPrice
{
    /// <summary>Сохраняет исходную цену и сведения о её источнике.</summary>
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

    /// <summary>Идентификатор записи о цене.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Идентификатор продукта в справочнике.</summary>
    public Guid ProductId { get; private set; }

    /// <summary>Источник данных о цене, например Росстат.</summary>
    public string Source { get; private set; }

    /// <summary>Название или код позиции в исходных данных.</summary>
    public string SourceItem { get; private set; }

    /// <summary>Город, для которого опубликована цена.</summary>
    public string City { get; private set; }

    /// <summary>Дата, обозначающая период наблюдения за ценой.</summary>
    public DateOnly Period { get; private set; }

    /// <summary>Обозначение единицы наблюдения в источнике, например «кг».</summary>
    public string Unit { get; private set; }

    /// <summary>Количество продукта в одной единице наблюдения, например 1000 г для килограмма.</summary>
    public decimal UnitQuantity { get; private set; }

    /// <summary>Исходная цена одной единицы наблюдения в рублях.</summary>
    public decimal Price { get; private set; }

    /// <summary>Цена в рублях после корректировки администратором или <see langword="null"/>, если корректировки нет.</summary>
    public decimal? AdjustedPrice { get; private set; }

    /// <summary>Дата и время импорта цены в UTC.</summary>
    public DateTimeOffset ImportedAt { get; private set; }

    /// <summary>Задаёт цену для этого периода без изменения исходной цены. Значение <see langword="null"/> отменяет корректировку.</summary>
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
