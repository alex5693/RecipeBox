using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models;

public class Comment
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Comentariul este obligatoriu")]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    //cheie externa catre utilizator
    public string UserId { get; set; } = string.Empty;

    public virtual ApplicationUser User { get; set; } = null!;

    //cheie externa catre reteta
    public int RecipeId { get; set; }

    public virtual Recipe Recipe { get; set; } = null!;
}