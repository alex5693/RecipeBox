using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class RecipeIngredient
{
    public int RecipeId { get; set; }

    public int IngredientId { get; set; }

    [Required]
    public string Quantity { get; set; } = string.Empty;

    public virtual Recipe Recipe { get; set; } = null!;

    public virtual Ingredient Ingredient { get; set; } = null!;
}