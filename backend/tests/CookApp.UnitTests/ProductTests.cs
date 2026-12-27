using CookApp.Domain.Entities;

namespace CookApp.UnitTests;

public class ProductTests
{
    private readonly Guid _productId = Guid.NewGuid();

    [Fact]
    public void ProposalKeepsAuthorAndNormalizedNameAfterApproval()
    {
        var userId = Guid.NewGuid();
        var product = Product.Propose(" Рис ", BaseUnit.Gram, userId);
        Assert.Equal(ApprovalStatus.Pending, product.ApprovalStatus);
        Assert.Equal("Рис", product.Name);
        Assert.Equal("РИС", product.NormalizedName);
        product.Approve();
        Assert.Equal(ApprovalStatus.Approved, product.ApprovalStatus);
        Assert.Equal(userId, product.ProposedById);
    }

    [Fact]
    public void ProductValidatesNameUnitAndProposer()
    {
        Assert.Throws<ArgumentException>(() => Product.Propose("Рис", BaseUnit.Gram, Guid.Empty));
        Assert.Throws<ArgumentException>(() => Product.CreateApproved(" ", BaseUnit.Gram));
        Assert.Throws<ArgumentException>(() => Product.CreateApproved(new string('a', 121), BaseUnit.Piece));
        Assert.Throws<ArgumentOutOfRangeException>(() => Product.CreateApproved("Рис", (BaseUnit)99));
    }

    [Fact]
    public void AdjustmentCanBeClearedWithoutChangingImportedPrice()
    {
        var price = CreatePrice(100.123456m);
        price.AdjustPrice(110m);
        Assert.Equal(110m, price.AdjustedPrice);
        Assert.Equal(100.123456m, price.Price);
        price.AdjustPrice(null);
        Assert.Null(price.AdjustedPrice);
        Assert.Equal(100.123456m, price.Price);
    }

    [Fact]
    public void BothPricesMustBePositiveAndFitStorageWithoutRounding()
    {
        var price = CreatePrice(100m);
        price.AdjustPrice(110m);
        foreach (var value in new[] { -1m, 0m, 0.0000001m, 1_000_000_000_000m })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CreatePrice(value));
            Assert.Throws<ArgumentOutOfRangeException>(() => price.AdjustPrice(value));
            Assert.Equal(110m, price.AdjustedPrice);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ObservationPackMinimumAndStepMustBePositive(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreatePrice(100m, value));
        Assert.Throws<ArgumentOutOfRangeException>(() => PurchaseOption.Pack(_productId, value));
        Assert.Throws<ArgumentOutOfRangeException>(() => PurchaseOption.ByWeight(_productId, value, 1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => PurchaseOption.ByWeight(_productId, 100m, value));
    }

    [Fact]
    public void PurchaseOptionsKeepPacksSeparateFromWeightRules()
    {
        var pack = PurchaseOption.Pack(_productId, 500m);
        Assert.Equal(500m, pack.PackQuantity);
        Assert.Null(pack.MinQuantity);
        Assert.Null(pack.SaleStep);

        var weight = PurchaseOption.ByWeight(_productId, 100m, 10m);
        Assert.Null(weight.PackQuantity);
        Assert.Equal(100m, weight.MinQuantity);
        Assert.Equal(10m, weight.SaleStep);
    }

    private ProductPrice CreatePrice(decimal price, decimal unitQuantity = 1000m) =>
        new(_productId, "Росстат", "Рис", "Казань", new DateOnly(2026, 10, 1), "кг", unitQuantity, price,
            DateTimeOffset.UtcNow);
}
