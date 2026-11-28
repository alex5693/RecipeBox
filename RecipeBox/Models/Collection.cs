using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class Collection
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public bool IsPublic { get; set; }

    //cheie externa catre utilizator
    public string UserId { get; set; } = string.Empty;

    public virtual ApplicationUser User { get; set; } = null!;

    public virtual ICollection<CollectionRecipe> CollectionRecipes
    { get; set; } = new List<CollectionRecipe>();
}