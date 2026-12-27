using System.Text.Json;
using CookApp.Domain.Entities;

namespace CookApp.UnitTests;

public class FavoriteTests
{
    [Fact]
    public void NewFavorite()
    {
        var userId = Guid.NewGuid();
        var recipeId = Guid.NewGuid();
        var favorite = new Favorite(userId, recipeId);
        Assert.Equal(userId, favorite.UserId);
        Assert.Equal(recipeId, favorite.RecipeId);
    }
}
