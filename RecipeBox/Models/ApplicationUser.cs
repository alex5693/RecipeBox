using Microsoft.AspNetCore.Identity;

namespace RecipeBox.Models;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? About { get; set; }

    public string? ProfileImage { get; set; }

    public virtual ICollection<Recipe> Recipes { get; set; }
        = new List<Recipe>();

    public virtual ICollection<Comment> Comments { get; set; }
        = new List<Comment>();

    public virtual ICollection<Vote> Votes { get; set; }
        = new List<Vote>();

    public virtual ICollection<Collection> Collections { get; set; }
        = new List<Collection>();
}