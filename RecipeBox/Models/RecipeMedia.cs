using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class RecipeMedia
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string MediaType { get; set; } = string.Empty;

    [Required]
    public string Url { get; set; } = string.Empty;

    //cheie externa catre reteta
    public int RecipeId { get; set; }

    public virtual Recipe Recipe { get; set; } = null!;
}