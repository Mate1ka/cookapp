using CookApp.Domain.Entities;

namespace CookApp.UnitTests;

public class FavoriteTests
{
    private static readonly DateTimeOffset AddedAt = new(2026, 10, 1, 12, 0, 0, TimeSpan.FromHours(3));
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Recipe _recipe = new(Guid.NewGuid(), "Гарнир", 4,
        [(Product.CreateApproved("Рис", BaseUnit.Gram), 400m)], ["Отварить рис"]);

    [Fact]
    public void PublicRecipeByAnotherAuthorStoresIdsAndUtcTime()
    {
        _recipe.Publish();

        var favorite = new Favorite(_userId, _recipe, AddedAt);

        Assert.Equal(_userId, favorite.UserId);
        Assert.Equal(_recipe.Id, favorite.RecipeId);
        Assert.Equal(new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero), favorite.CreatedAt);
        Assert.Equal(TimeSpan.Zero, favorite.CreatedAt.Offset);
    }

    [Fact]
    public void AuthorCannotAddOwnPublicRecipe()
    {
        _recipe.Publish();

        Assert.Throws<InvalidOperationException>(() => new Favorite(_recipe.AuthorId, _recipe, AddedAt));
    }

    [Fact]
    public void PrivateRecipeCannotBeAdded()
    {
        Assert.Throws<InvalidOperationException>(() => new Favorite(_userId, _recipe, AddedAt));
        Assert.Equal(RecipeVisibility.Private, _recipe.Visibility);
    }

    [Fact]
    public void HiddenRecipeCannotBeAddedEvenThoughItIsPublished()
    {
        _recipe.Publish();
        _recipe.Hide();

        Assert.Equal(RecipeVisibility.Public, _recipe.Visibility);
        Assert.Throws<InvalidOperationException>(() => new Favorite(_userId, _recipe, AddedAt));
    }

    [Fact]
    public void RestoredPublicRecipeCanBeAdded()
    {
        _recipe.Publish();
        _recipe.Hide();
        _recipe.Restore();

        var favorite = new Favorite(_userId, _recipe, AddedAt);

        Assert.Equal(_recipe.Id, favorite.RecipeId);
    }

    [Fact]
    public void UnpublishedRecipeCannotBeAdded()
    {
        _recipe.Publish();
        _recipe.Unpublish();

        Assert.Throws<InvalidOperationException>(() => new Favorite(_userId, _recipe, AddedAt));
    }

    [Fact]
    public void EmptyUserIdIsRejected()
    {
        _recipe.Publish();

        Assert.Throws<ArgumentException>(() => new Favorite(Guid.Empty, _recipe, AddedAt));
    }

    [Fact]
    public void NullRecipeIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new Favorite(_userId, null!, AddedAt));
    }
}
