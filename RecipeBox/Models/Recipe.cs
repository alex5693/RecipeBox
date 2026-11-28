using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class Recipe
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public int PreparationTime { get; set; }

    public int Servings { get; set; }

    public DateTime CreatedAt { get; set; }

    //cheie externa catre utilizator
    public string UserId { get; set; } = string.Empty;

    public virtual ApplicationUser User { get; set; } = null!;

    //cheie externa catre categorie
    public int CategoryId { get; set; }

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<Comment> Comments { get; set; }
        = new List<Comment>();

    public virtual ICollection<Vote> Votes { get; set; }
        = new List<Vote>();

    public virtual ICollection<RecipeMedia> RecipeMedias { get; set; }
        = new List<RecipeMedia>();

    public virtual ICollection<RecipeIngredient> RecipeIngredients
    { get; set; } = new List<RecipeIngredient>();

    public virtual ICollection<RecipeTag> RecipeTags
    { get; set; } = new List<RecipeTag>();

    public virtual ICollection<CollectionRecipe> CollectionRecipes
    { get; set; } = new List<CollectionRecipe>();
}