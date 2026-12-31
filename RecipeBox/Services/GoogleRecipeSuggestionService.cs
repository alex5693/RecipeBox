using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;

namespace RecipeBox.Services;

public class GoogleRecipeSuggestionService : IRecipeSuggestionService
{
    private readonly HttpClient _httpClient; // obiect trimitere cereri catre google
    private readonly string _apiKey;
    private readonly ILogger<GoogleRecipeSuggestionService> _logger; // obiect inregistrare erori
    private readonly ApplicationDbContext db;

    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";

    private readonly string _modelName;

    public GoogleRecipeSuggestionService(HttpClient httpClient, IConfiguration configuration, ILogger<GoogleRecipeSuggestionService> logger, ApplicationDbContext context)
    {
        _httpClient = httpClient;
        // configuration citeste setarile aplicatiei (appsettings.json aici)
        _apiKey = configuration["GoogleAI:ApiKey"] ?? string.Empty;
        _modelName = configuration["GoogleAI:Model"] ?? "gemini-3.5-flash-lite";

        _logger = logger;
        db = context;

        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("x-goog-api-key", _apiKey);
        }

        // raspuns HTTP in format json  
        _httpClient.DefaultRequestHeaders.Accept.Add(
           new MediaTypeWithQualityHeaderValue("application/json"));

        // daca cererea nu se finalizeaza in 20 de sec e anulata si se da exceptie
        _httpClient.Timeout = TimeSpan.FromSeconds(20);
    }

    public async Task<RecipeSuggestionResult> SuggestAsync(string title, List<string> ingredients)
    {
        //verificare cheie API
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            return new RecipeSuggestionResult
            {
                ErrorMessage = "Cheia API nu este configurata"
            };
        }

        //verificare date reteta
        ingredients = ingredients
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => i.Trim())
            .ToList();

        if (string.IsNullOrWhiteSpace(title) || ingredients.Count == 0)
        {
            return new RecipeSuggestionResult
            {
                ErrorMessage = "Introduceti titlul si ingredientele"
            };
        }

        try
        {
            //preluare categorii existente
            var categories = await db.Categories.ToListAsync();

            var categoryList = string.Join(", ", categories.Select(c => $"{c.Id}: {c.Name}"));

            //construire prompt
            var prompt = $@"Analyze the recipe and suggest 2-3 tags and 2-3 categories.Respond ONLY with a JSON object in this format:
{{""tags"": [""tag1"", ""tag2""], ""categoryIds"": [1, 2]}}

Rules:
- Suggest 2 or 3 distinct tags.
- Suggest 2 or 3 distinct category IDs.
- Use only categories from the provided list.
- Write the tags in Romanian.
- Do not include any other text.

Recipe title: {title}

Ingredients: {string.Join(", ", ingredients)}

Available categories: {categoryList}
";

            //construire request
            var requestBody = new GoogleAiRequest
            {
                Contents = new List<GoogleAiContent>
                {
                    new GoogleAiContent
                    {
                        Parts = new List<GoogleAiPart>
                        {
                            new GoogleAiPart { Text = prompt }
                        }
                    }
                },
                GenerationConfig = new GoogleAiGenerationConfig
                {
                    // raspuns AI sa fie JSON
                    ResponseMimeType = "application/json",
                    MaxOutputTokens = 1024
                }
            };

            // transforma din obiect C# in JSON
            var jsonContent = JsonSerializer.Serialize(requestBody);
            // pregatire JSON pt introducere in corpul unei cereri HTTP
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var requestUrl = $"{BaseUrl}{_modelName}:generateContent";

            //trimitere request
            var response = await _httpClient.PostAsync(requestUrl, content);

            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Eroare Google AI API: {StatusCode}", response.StatusCode);

                return new RecipeSuggestionResult
                {
                    ErrorMessage = $"Eroare API: {response.StatusCode}"
                };
            }

            //prelucrare raspuns
            // din json in obiect c#
            var googleResponse = JsonSerializer.Deserialize<GoogleAiResponse>(responseContent);

            // textul generat de AI
            var assistantMessage = googleResponse?
                .Candidates?.FirstOrDefault()?
                .Content?.Parts?.FirstOrDefault()?.Text;

            if (string.IsNullOrWhiteSpace(assistantMessage))
            {
                return new RecipeSuggestionResult
                {
                    ErrorMessage = "Raspuns gol de la API"
                };
            }

            var cleanedResponse = CleanJsonResponse(assistantMessage);

            // raspuns ai sa fie obiect c#
            var suggestionData = JsonSerializer.Deserialize<RecipeSuggestionResponse>(cleanedResponse);

            if (suggestionData == null || suggestionData.Tags == null || suggestionData.CategoryIds == null)
            {
                return new RecipeSuggestionResult
                {
                    ErrorMessage = "Raspuns AI invalid"
                };
            }

            //validare tag-uri
            var tags = suggestionData.Tags
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim().ToLower())
                .Distinct()
                .Take(3)
                .ToList();

            //validare categorii
            var validCategories = categories
                .Where(c => suggestionData.CategoryIds.Contains(c.Id)) //daca id uri recomandate sunt in baza de date le selecteaza
                .Take(3)
                .ToList();

            if (tags.Count < 2 || validCategories.Count < 2)
            {
                return new RecipeSuggestionResult
                {
                    ErrorMessage = "AI nu a returnat suficiente sugestii valide"
                };
            }

            return new RecipeSuggestionResult
            {
                Tags = tags,
                Categories = validCategories,
                Success = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Eroare la generarea sugestiilor AI.");

            return new RecipeSuggestionResult
            {
                ErrorMessage = "Sugestiile AI nu au putut fi generate."
            };
        }
    }

    private static string CleanJsonResponse(string response)
    {
        var cleaned = response.Trim();

        if (cleaned.StartsWith("```json"))
        {
            cleaned = cleaned.Substring(7);
        }
        else if (cleaned.StartsWith("```"))
        {
            cleaned = cleaned.Substring(3);
        }

        if (cleaned.EndsWith("```"))
        {
            cleaned = cleaned.Substring(0, cleaned.Length - 3);
        }

        return cleaned.Trim();
    }
}

//clase pentru request si response

public class GoogleAiRequest
{
    [JsonPropertyName("contents")]
    public List<GoogleAiContent> Contents { get; set; } = new();

    [JsonPropertyName("generationConfig")]
    public GoogleAiGenerationConfig? GenerationConfig { get; set; }
}

public class GoogleAiContent
{
    [JsonPropertyName("parts")]
    public List<GoogleAiPart> Parts { get; set; } = new();
}

public class GoogleAiPart
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

public class GoogleAiGenerationConfig
{
    [JsonPropertyName("maxOutputTokens")]
    public int MaxOutputTokens { get; set; }

    [JsonPropertyName("responseMimeType")]
    public string? ResponseMimeType { get; set; }
}

public class GoogleAiResponse
{
    [JsonPropertyName("candidates")]
    public List<GoogleAiCandidate>? Candidates { get; set; }
}

public class GoogleAiCandidate
{
    [JsonPropertyName("content")]
    public GoogleAiContent? Content { get; set; }
}