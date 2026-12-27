using CookApp.Domain.Entities;

namespace CookApp.UnitTests;

public class RecipeTests
{
    private readonly Guid _authorId = Guid.NewGuid();
    private readonly Product _rice = Product.CreateApproved("Рис", BaseUnit.Gram);

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void NewRecipeIsPrivateAndKeepsFractionalAndRepeatedIngredients(int servings)
    {
        var egg = Product.CreateApproved("Яйцо", BaseUnit.Piece);
        var recipe = new Recipe(_authorId, " Рис ", servings, [(_rice, 1_000_000m), (egg, 0.5m), (_rice, 0.001m)],
            ["Промыть", "Варить"], cookingTimeMinutes: 1440);

        Assert.Equal(RecipeVisibility.Private, recipe.Visibility);
        Assert.False(recipe.IsPubliclyVisible);
        Assert.Equal("Рис", recipe.Title);
        Assert.Equal(servings, recipe.Servings);
        Assert.Equal([1_000_000m, 0.5m, 0.001m], recipe.Ingredients.Select(i => i.Quantity));
        Assert.All(recipe.Ingredients, i => Assert.Equal(recipe.Id, i.RecipeId));
        Assert.Equal([1, 2], recipe.Steps.Select(s => s.Position));
        Assert.All(recipe.Steps, s => Assert.Equal(recipe.Id, s.RecipeId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void ServingsMustBeInRange(int servings)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Recipe(_authorId, "Рис", servings, [(_rice, 400m)], ["Варить"]));
    }

    [Fact]
    public void InvalidQuantitiesAreRejectedWithoutRounding()
    {
        foreach (var quantity in new[] { -1m, 0m, 0.0001m, 1_000_000.001m })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Recipe(_authorId, "Рис", 4, [(_rice, quantity)], ["Варить"]));
        }
    }

    [Fact]
    public void BothIngredientsAndStepsAreRequired()
    {
        Assert.Throws<ArgumentException>(() => new Recipe(_authorId, "Рис", 4, [], ["Варить"]));
        Assert.Throws<ArgumentException>(() => new Recipe(_authorId, "Рис", 4, [(_rice, 400m)], []));
    }

    [Fact]
    public void TitleAndStepMustBeNonBlankAndRespectLengthLimits()
    {
        var recipe = CreateRecipe();
        foreach (var title in new[] { " ", new string('a', 201) })
        {
            Assert.Throws<ArgumentException>(() => recipe.Update(title, 1, [(_rice, 1m)], ["Варить"]));
        }

        foreach (var step in new[] { " ", new string('a', 2001) })
        {
            Assert.Throws<ArgumentException>(() => recipe.Update("Рис", 1, [(_rice, 1m)], [step]));
        }
    }

    [Fact]
    public void UpdateChecksOptionalFieldsAndRenumbersSteps()
    {
        var recipe = CreateRecipe();
        Assert.Throws<ArgumentException>(() =>
            recipe.Update("Каша", 2, [(_rice, 50m)], ["Варить"], new string('a', 2001)));
        foreach (var minutes in new[] { 0, 1441 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                recipe.Update("Каша", 2, [(_rice, 50m)], ["Варить"], cookingTimeMinutes: minutes));
        }

        recipe.Update("Каша", 2, [(_rice, 50m)], ["Промыть", "Варить"], "На завтрак", 1);
        Assert.Equal("Каша", recipe.Title);
        Assert.Equal(2, recipe.Servings);
        Assert.Equal(50m, Assert.Single(recipe.Ingredients).Quantity);
        Assert.Equal([(1, "Промыть"), (2, "Варить")], recipe.Steps.Select(s => (s.Position, s.Text)));
    }

    [Fact]
    public void InvalidLastStepLeavesOriginalRecipeIntact()
    {
        var recipe = CreateRecipe();
        var updatedAt = recipe.UpdatedAt;
        Assert.Throws<ArgumentException>(() =>
            recipe.Update("Каша", 2, [(_rice, 50m)], ["Промыть", " "]));

        Assert.Equal("Рис", recipe.Title);
        Assert.Equal(4, recipe.Servings);
        Assert.Equal(400m, Assert.Single(recipe.Ingredients).Quantity);
        Assert.Equal("Варить", Assert.Single(recipe.Steps).Text);
        Assert.Equal(updatedAt, recipe.UpdatedAt);
    }

    [Fact]
    public void OnlyProposerCanUsePendingProductAndPublicationRequiresExplicitApproval()
    {
        var saffron = Product.Propose("Шафран", BaseUnit.Gram, _authorId);
        Assert.Throws<InvalidOperationException>(() =>
            new Recipe(Guid.NewGuid(), "Плов", 4, [(saffron, 1m)], ["Добавить"]));

        var recipe = new Recipe(_authorId, "Плов", 4, [(saffron, 1m)], ["Добавить"]);
        Assert.Throws<InvalidOperationException>(recipe.Publish);
        Assert.Equal(RecipeVisibility.Private, recipe.Visibility);

        saffron.Approve();
        Assert.False(recipe.IsPubliclyVisible);
        recipe.Publish();
        Assert.True(recipe.IsPubliclyVisible);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PublishedRecipeRejectsPendingProductEvenWhenHidden(bool hidden)
    {
        var recipe = CreateRecipe();
        recipe.Publish();
        if (hidden)
        {
            recipe.Hide();
        }

        var saffron = Product.Propose("Шафран", BaseUnit.Gram, _authorId);
        Assert.Throws<InvalidOperationException>(() =>
            recipe.Update("Плов", 4, [(_rice, 400m), (saffron, 1m)], ["Добавить"]));
        Assert.Equal(_rice.Id, Assert.Single(recipe.Ingredients).ProductId);
        Assert.Equal("Рис", recipe.Title);
    }

    [Fact]
    public void ArchivedProductCanStayButCannotBeAddedToNewRows()
    {
        var recipe = CreateRecipe();
        recipe.Publish();
        _rice.Archive();
        recipe.Update("Гарнир", 4, [(_rice, 400m)], ["Варить"]);
        Assert.True(recipe.IsPubliclyVisible);
        Assert.Throws<InvalidOperationException>(() => CreateRecipe());
        Assert.Throws<InvalidOperationException>(() =>
            recipe.Update("Гарнир", 4, [(_rice, 400m), (_rice, 20m)], ["Варить"]));

        _rice.Restore();
        Assert.Equal(_rice.Id, Assert.Single(CreateRecipe().Ingredients).ProductId);
    }

    [Fact]
    public void ModerationCanHideAndRestorePublication()
    {
        var recipe = CreateRecipe();
        Assert.Throws<InvalidOperationException>(recipe.Hide);
        Assert.Throws<InvalidOperationException>(recipe.Restore);
        recipe.Publish();
        recipe.Hide();
        Assert.False(recipe.IsPubliclyVisible);
        Assert.Equal(RecipeVisibility.Public, recipe.Visibility);
        Assert.Throws<InvalidOperationException>(recipe.Publish);
        recipe.Restore();
        Assert.True(recipe.IsPubliclyVisible);
    }

    [Fact]
    public void UnpublishingCannotBypassModerationAndRestoringRespectsAuthorPrivacy()
    {
        var recipe = CreateRecipe();
        recipe.Publish();
        recipe.Hide();
        recipe.Unpublish();
        Assert.Throws<InvalidOperationException>(recipe.Publish);
        recipe.Restore();
        Assert.Equal(RecipeVisibility.Private, recipe.Visibility);
        Assert.False(recipe.IsPubliclyVisible);
        recipe.Publish();
        Assert.True(recipe.IsPubliclyVisible);
    }

    private Recipe CreateRecipe() => new(_authorId, "Рис", 4, [(_rice, 400m)], ["Варить"]);
}
