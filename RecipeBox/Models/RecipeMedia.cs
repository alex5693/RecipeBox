using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class RecipeMedia
{
    [Key]
    public int Id { get; set; }

    public int RecipeId { get; set; }

    [Required]
    public string MediaType { get; set; } = string.Empty;

    [Required]
    public string MediaUrl { get; set; } = string.Empty;

    public virtual Recipe Recipe { get; set; } = null!;
}