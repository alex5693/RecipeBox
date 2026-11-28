using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class Ingredient
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<RecipeIngredient> RecipeIngredients
    { get; set; } = new List<RecipeIngredient>();
}