namespace CookApp.Domain.Entities;

public sealed class RecipeStep
{
    internal RecipeStep(Guid recipeId, int position, string text)
    {
        RecipeId = recipeId;
        Position = position;
        Text = Guard.Required(text, 2000);
    }

    public Guid RecipeId { get; private set; }
    public int Position { get; private set; }
    public string Text { get; private set; }
}
