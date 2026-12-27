namespace CookApp.Domain.Entities;

/// <summary>Вариант покупки продукта в упаковке или на вес.</summary>
public sealed class PurchaseOption
{
    private PurchaseOption(Guid productId, decimal? packQuantity, decimal? minQuantity, decimal? saleStep)
    {
        ProductId = Guard.Id(productId);
        PackQuantity = packQuantity;
        MinQuantity = minQuantity;
        SaleStep = saleStep;
    }

    /// <summary>Идентификатор варианта покупки.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Идентификатор продукта, к которому относится вариант покупки.</summary>
    public Guid ProductId { get; private set; }

    /// <summary>Количество продукта в одной упаковке в базовых единицах. Для продажи на вес равно <see langword="null"/>.</summary>
    public decimal? PackQuantity { get; private set; }

    /// <summary>Минимальное количество для покупки на вес в базовых единицах. Для упаковки равно <see langword="null"/>.</summary>
    public decimal? MinQuantity { get; private set; }

    /// <summary>Шаг увеличения количества при покупке на вес в базовых единицах. Для упаковки равен <see langword="null"/>.</summary>
    public decimal? SaleStep { get; private set; }

    /// <summary>Создаёт вариант покупки целыми упаковками заданного размера.</summary>
    public static PurchaseOption Pack(Guid productId, decimal packQuantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(packQuantity);
        return new(productId, packQuantity, null, null);
    }

    /// <summary>Задаёт минимальное количество и шаг продажи продукта на вес.</summary>
    public static PurchaseOption ByWeight(Guid productId, decimal minQuantity, decimal saleStep)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minQuantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(saleStep);
        return new(productId, null, minQuantity, saleStep);
    }
}
