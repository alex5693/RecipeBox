using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class Category
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<Recipe> Recipes { get; set; }
        = new List<Recipe>();
}