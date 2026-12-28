using CookApp.Domain.Entities;
using CookApp.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CookApp.IntegrationTests;

public class PersistenceTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact(Skip = "Set ConnectionStrings__CookApp to test PostgreSQL.",
        SkipType = typeof(PostgresTests), SkipUnless = nameof(PostgresTests.ShouldTestPostgres))]
    public async Task EmailKeepsOriginalSpellingAndIsUniqueIgnoringCase()
    {
        var token = TestContext.Current.CancellationToken;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CookAppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(token);

        var email = $"Anna-{Guid.NewGuid():N}@example.org";
        var user = new User(email, "hash", "Анна");
        db.Users.Add(user);
        await db.SaveChangesAsync(token);
        db.ChangeTracker.Clear();

        Assert.Equal(email, (await db.Users.SingleAsync(x => x.Id == user.Id, token)).Email);
        db.Users.Add(new User(email.ToUpperInvariant(), "hash", "Другой пользователь"));
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(token));
        var postgres = Assert.IsType<PostgresException>(error.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal("IX_Users_NormalizedEmail", postgres.ConstraintName);
    }

    [Fact(Skip = "Set ConnectionStrings__CookApp to test PostgreSQL.",
        SkipType = typeof(PostgresTests), SkipUnless = nameof(PostgresTests.ShouldTestPostgres))]
    public async Task RecipeCanBeLoadedEditedAndPublished()
    {
        var token = TestContext.Current.CancellationToken;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CookAppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(token);

        var author = new User($"{Guid.NewGuid():N}@example.org", "hash", "Анна");
        var product = Product.Propose($"Рис {Guid.NewGuid():N}", BaseUnit.Gram, author.Id);
        var recipe = new Recipe(author.Id, "Каша", 2, [(product, 100m), (product, 0.125m)], ["Промыть", "Варить"]);
        db.AddRange(author, recipe);
        await db.SaveChangesAsync(token);
        db.ChangeTracker.Clear();

        var loaded = await db.Recipes.SingleAsync(x => x.Id == recipe.Id, token);
        Assert.Equal(100.125m, loaded.Ingredients.Sum(x => x.Quantity));
        Assert.Equal(["Промыть", "Варить"], loaded.Steps.Select(x => x.Text));
        Assert.Throws<InvalidOperationException>(loaded.Publish);

        var rice = loaded.Ingredients[0].Product;
        rice.Approve();
        loaded.Update("Рис", 1, [(rice, 50m)], ["Сварить рис"]);
        loaded.Publish();
        await db.SaveChangesAsync(token);
        db.ChangeTracker.Clear();

        var updated = await db.Recipes.SingleAsync(x => x.Id == recipe.Id, token);
        Assert.True(updated.IsPubliclyVisible);
        Assert.Equal(50m, Assert.Single(updated.Ingredients).Quantity);
        Assert.Equal("Сварить рис", Assert.Single(updated.Steps).Text);
    }

    [Fact(Skip = "Set ConnectionStrings__CookApp to test PostgreSQL.",
        SkipType = typeof(PostgresTests), SkipUnless = nameof(PostgresTests.ShouldTestPostgres))]
    public async Task PriceKeepsSourceValueAndRejectsDuplicateObservationForAnotherProduct()
    {
        var token = TestContext.Current.CancellationToken;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CookAppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(token);

        var item = Guid.NewGuid().ToString("N");
        var rice = Product.CreateApproved($"Рис {item}", BaseUnit.Gram);
        var other = Product.CreateApproved($"Рисовая крупа {item}", BaseUnit.Gram);
        ProductPrice Observation(Product product) => new(product.Id, "Росстат", item, "Казань",
            new DateOnly(2026, 10, 1), "кг", 1000m, 123.456789m, DateTimeOffset.UtcNow);
        var price = Observation(rice);
        db.AddRange(rice, other, price, PurchaseOption.Pack(rice.Id, 900m), PurchaseOption.ByWeight(rice.Id, 100m, 10m));
        await db.SaveChangesAsync(token);
        price.AdjustPrice(111.123456m);
        await db.SaveChangesAsync(token);
        db.ChangeTracker.Clear();

        var saved = await db.ProductPrices.SingleAsync(x => x.Id == price.Id, token);
        Assert.Equal(123.456789m, saved.Price);
        Assert.Equal(111.123456m, saved.AdjustedPrice);
        Assert.Equal(2, await db.PurchaseOptions.CountAsync(x => x.ProductId == rice.Id, token));

        db.ProductPrices.Add(Observation(other));
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(token));
        var postgres = Assert.IsType<PostgresException>(error.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal("IX_ProductPrices_Source_SourceItem_City_Period", postgres.ConstraintName);
    }
}
