using System.ComponentModel.DataAnnotations;
namespace RecipeBox.Models
{
    public class CollectionInputModel
    {
        [Required(ErrorMessage = "Numele colectiei este obligatoriu")]
        public string Name { get; set; } = string.Empty;

        public bool IsPublic { get; set; }
    }
}
