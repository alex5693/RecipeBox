using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class Recipe
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea este obligatorie")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Timpul de preparare trebuie sa fie pozitiv")]
    public int PreparationTime { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Numarul de portii trebuie sa fie pozitiv")]
    public int Servings { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    //cheie externa catre utilizator
    public string UserId { get; set; } = string.Empty;

    public virtual ApplicationUser User { get; set; } = null!;

    //cheie externa catre categorie
    [Range(1, int.MaxValue, ErrorMessage = "Selectati o categorie")]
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