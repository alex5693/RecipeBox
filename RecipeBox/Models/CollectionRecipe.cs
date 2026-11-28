namespace RecipeBox.Models;

public class CollectionRecipe
{
    public int CollectionId { get; set; }

    public int RecipeId { get; set; }

    public virtual Collection Collection { get; set; } = null!;

    public virtual Recipe Recipe { get; set; } = null!;
}