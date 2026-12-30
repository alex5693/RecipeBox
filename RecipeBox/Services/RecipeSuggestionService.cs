using RecipeBox.Models;
using System.Text.Json.Serialization;

namespace RecipeBox.Services;

// rezultat final
public class RecipeSuggestionResult
{
    public List<string> Tags { get; set; } = new();

    public List<Category> Categories { get; set; } = new();

    public bool Success { get; set; } = false;

    public string? ErrorMessage { get; set; }
}

//permite schimbarea serviciului AI
public interface IRecipeSuggestionService
{
    Task<RecipeSuggestionResult> SuggestAsync(string title, List<string> ingredients);
}


// raspuns brut de la AI
public class RecipeSuggestionResponse
{
    [JsonPropertyName("tags")]
    public List<string>? Tags { get; set; }

    [JsonPropertyName("categoryIds")]
    public List<int>? CategoryIds { get; set; }
}
