using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class Tag
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<RecipeTag> RecipeTags
    { get; set; } = new List<RecipeTag>();
}