namespace CookApp.Domain.Entities;

public sealed class PurchaseOption
{
    private PurchaseOption(Guid productId, decimal? packQuantity, decimal? minQuantity, decimal? saleStep)
    {
        ProductId = Guard.Id(productId);
        PackQuantity = packQuantity;
        MinQuantity = minQuantity;
        SaleStep = saleStep;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProductId { get; private set; }
    public decimal? PackQuantity { get; private set; }
    public decimal? MinQuantity { get; private set; }
    public decimal? SaleStep { get; private set; }

    public static PurchaseOption Pack(Guid productId, decimal packQuantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(packQuantity);
        return new(productId, packQuantity, null, null);
    }

    public static PurchaseOption ByWeight(Guid productId, decimal minQuantity, decimal saleStep)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minQuantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(saleStep);
        return new(productId, null, minQuantity, saleStep);
    }
}
