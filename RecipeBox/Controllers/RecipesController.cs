using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;
using System.Text.RegularExpressions;

namespace RecipeBox.Controllers;

public class RecipesController : Controller
{
    //constructor
    private readonly ApplicationDbContext db;
    private readonly IWebHostEnvironment env;
    private readonly UserManager<ApplicationUser> _userManager;

    public RecipesController(ApplicationDbContext context, IWebHostEnvironment environment, UserManager<ApplicationUser> userManager)
    {
        db = context;
        env = environment;
        _userManager = userManager;
    }

    private async Task<List<SelectListItem>> GetAllCategories()
    {
        var categories = await db.Categories.ToListAsync();

        var list = new List<SelectListItem>();

        foreach (var category in categories)
        {
            list.Add(new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.Name
            });
        }

        return list;
    }

    //create GET
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        Recipe recipe = new Recipe();

        ViewBag.Categories = await GetAllCategories();

        ViewBag.Ingredients = new List<string>();

        return View(recipe);
    }

    private async Task ValidateRecipe(
    Recipe recipe, List<string> ingredients)
    {
        ModelState.Remove("User");
        ModelState.Remove("UserId");
        ModelState.Remove("Category");

        if (ingredients.Count == 0)
        {
            ModelState.AddModelError("Ingredients", "Adaugati cel putin un ingredient");
        }

        if (!await db.Categories.AnyAsync(
            c => c.Id == recipe.CategoryId))
        {
            ModelState.AddModelError("CategoryId", "Categoria selectata nu exista");
        }
    }

    private async Task AddIngredients(
    Recipe recipe, List<string> ingredients)
    {
        foreach (string name in ingredients)
        {
            Ingredient? ingredient = await db.Ingredients.FirstOrDefaultAsync(i => i.Name == name);

            if (ingredient == null)
            {
                ingredient = new Ingredient
                {
                    Name = name
                };

                db.Ingredients.Add(ingredient);
            }

            RecipeIngredient ri = new RecipeIngredient
            {
                Recipe = recipe,
                Ingredient = ingredient
            };

            recipe.RecipeIngredients.Add(ri);
        }
    }

    //create POST
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(65 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 65 * 1024 * 1024)]
    public async Task<IActionResult> Create([Bind("Title,Description,PreparationTime,Servings,CategoryId")] Recipe recipe, List<string> ingredients, List<IFormFile>? mediaFiles, string? videoUrl)
    {
        //verificare ingrediente
        ingredients = ingredients
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => i.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        //validari
        await ValidateRecipe(recipe, ingredients);

        mediaFiles ??= new List<IFormFile>();

        ValidateMedia(mediaFiles);

        string? embedUrl = GetEmbedUrl(videoUrl);

        if (!string.IsNullOrWhiteSpace(videoUrl) && embedUrl == null)
        {
            ModelState.AddModelError("VideoUrl", "Introduceti un link YouTube valid");
        }

        //salvare
        if (ModelState.IsValid)
        {
            recipe.UserId = _userManager.GetUserId(User)!;

            recipe.CreatedAt = DateTime.Now;

            db.Recipes.Add(recipe);

            await AddIngredients(recipe, ingredients);

            await SaveMedia(recipe, mediaFiles);

            if (embedUrl != null)
            {
                AddEmbed(recipe, embedUrl);
            }

            await db.SaveChangesAsync();

            return RedirectToAction("Show", new { id = recipe.Id });
        }

        ViewBag.Categories = await GetAllCategories();
        ViewBag.Ingredients = ingredients;
        ViewBag.VideoUrl = videoUrl;

        return View(recipe);
    }

    //show
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Show(int id)
    {
        Recipe? recipe = await db.Recipes
            .Include(r => r.Category)
            .Include(r => r.User)
            .Include(r => r.RecipeIngredients)
                .ThenInclude(ri => ri.Ingredient)
            .Include(r => r.RecipeMedias)
            .Include(r => r.Votes)
            .Include(r => r.Comments)
            .ThenInclude(c => c.User)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe == null)
        {
            return NotFound();
        }

        return View(recipe);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVote(int id)
    {
        if (!await db.Recipes.AnyAsync(r => r.Id == id))
        {
            return NotFound();
        }

        string userId = _userManager.GetUserId(User)!;
        Vote? vote = await db.Votes.FindAsync(userId, id);

        if (vote == null)
        {
            Vote newVote = new Vote { UserId = userId, RecipeId = id };
            db.Votes.Add(newVote);
        }
        else
        {
            db.Votes.Remove(vote);
        }

        await db.SaveChangesAsync();
        return RedirectToAction("Show", new { id = id });
    }

    //edit GET
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Recipe? recipe = await db.Recipes
            .Include(r => r.RecipeIngredients)
            .ThenInclude(ri => ri.Ingredient)
            .Include(r => r.RecipeMedias)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe == null)
        {
            return NotFound();
        }

        if (recipe.UserId != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        ViewBag.Categories = await GetAllCategories();

        ViewBag.Ingredients = recipe.RecipeIngredients
            .Select(ri => ri.Ingredient.Name)
            .ToList();

        return View(recipe);
    }

    //edit POST
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(65 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 65 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, [Bind("Title,Description,PreparationTime,Servings,CategoryId")] Recipe requestRecipe, List<string> ingredients, List<IFormFile>? mediaFiles, List<int>? deleteMediaIds, string? videoUrl)
    {
        Recipe? recipe = await db.Recipes
            .Include(r => r.RecipeIngredients)
            .ThenInclude(ri => ri.Ingredient)
            .Include(r => r.RecipeMedias)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe == null)
        {
            return NotFound();
        }

        if (recipe.UserId != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        ingredients = ingredients
            .Where(i => !string.IsNullOrWhiteSpace(i))
            .Select(i => i.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        //validari
        await ValidateRecipe(requestRecipe, ingredients);

        mediaFiles ??= new List<IFormFile>();
        deleteMediaIds ??= new List<int>();

        ValidateMedia(mediaFiles);

        string? embedUrl = GetEmbedUrl(videoUrl);

        if (!string.IsNullOrWhiteSpace(videoUrl) && embedUrl == null)
        {
            ModelState.AddModelError("VideoUrl", "Introduceti un link YouTube valid");
        }

        if (ModelState.IsValid)
        {
            recipe.Title = requestRecipe.Title;
            recipe.Description = requestRecipe.Description;
            recipe.PreparationTime = requestRecipe.PreparationTime;
            recipe.Servings = requestRecipe.Servings;
            recipe.CategoryId = requestRecipe.CategoryId;

            var removed = recipe.RecipeIngredients
                .Where(ri => !ingredients.Contains(ri.Ingredient.Name, StringComparer.OrdinalIgnoreCase))
                .ToList();

            foreach (var ri in removed)
            {
                recipe.RecipeIngredients.Remove(ri);
                db.RecipeIngredients.Remove(ri);
            }

            var existing = recipe.RecipeIngredients
                .Select(ri => ri.Ingredient.Name)
                .ToList();

            var added = ingredients
                .Where(i => !existing.Contains(i, StringComparer.OrdinalIgnoreCase))
                .ToList();

            await AddIngredients(recipe, added);

            var removedMedia = recipe.RecipeMedias
                .Where(m => deleteMediaIds.Contains(m.Id))
                .ToList();

            foreach (var media in removedMedia)
            {
                recipe.RecipeMedias.Remove(media);
                db.RecipeMedias.Remove(media);
            }

            await SaveMedia(recipe, mediaFiles);

            if (embedUrl != null)
            {
                AddEmbed(recipe, embedUrl);
            }

            await db.SaveChangesAsync();

            foreach (var media in removedMedia)
            {
                DeleteMediaFile(media);
            }

            return RedirectToAction("Show", new { id = recipe.Id });
        }

        requestRecipe.Id = id;

        requestRecipe.RecipeMedias = recipe.RecipeMedias;

        ViewBag.Categories = await GetAllCategories();
        ViewBag.Ingredients = ingredients;
        ViewBag.VideoUrl = videoUrl;

        return View(requestRecipe);
    }

    //delete GET
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        Recipe? recipe = await db.Recipes.FindAsync(id);

        if (recipe == null)
        {
            return NotFound();
        }

        if (recipe.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        return View(recipe);
    }

    //deleteconfirmed POST
    [Authorize]
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        Recipe? recipe = await db.Recipes
            .Include(r => r.RecipeIngredients)
            .Include(r => r.RecipeMedias)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe == null)
        {
            return NotFound();
        }

        if (recipe.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var mediaList = recipe.RecipeMedias.ToList();

        db.RecipeMedias.RemoveRange(mediaList);

        db.RecipeIngredients.RemoveRange(recipe.RecipeIngredients);

        db.Recipes.Remove(recipe);

        await db.SaveChangesAsync();

        foreach (var media in mediaList)
        {
            DeleteMediaFile(media);
        }

        return RedirectToAction("Index", "Home");
    }

    private void ValidateMedia(List<IFormFile> files)
    {
        long totalSize = 0;

        foreach (var file in files)
        {
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            totalSize += file.Length;

            bool isImage = extension == ".jpg" || extension == ".jpeg" || extension == ".png";

            bool isVideo = extension == ".mp4";

            if (!isImage && !isVideo)
            {
                ModelState.AddModelError("MediaFiles", "Sunt permise doar fisiere JPG, JPEG, PNG si MP4");
                continue;
            }

            if (file.Length == 0)
            {
                ModelState.AddModelError("MediaFiles", "Fisierul este gol");
                continue;
            }

            if (isImage && file.Length > 10 * 1024 * 1024)
            {
                ModelState.AddModelError("MediaFiles", "Imaginea nu poate depasi 10 MB");
            }

            if (isVideo && file.Length > 50 * 1024 * 1024)
            {
                ModelState.AddModelError("MediaFiles", "Videoclipul nu poate depasi 50 MB");
            }
        }

        if (totalSize > 60 * 1024 * 1024)
        {
            ModelState.AddModelError("MediaFiles", "Totalul fisierelor nu poate depasi 60 MB");
        }
    }

    private async Task SaveMedia(
    Recipe recipe, List<IFormFile> files)
    {
        string folder = Path.Combine(env.WebRootPath, "uploads", "recipes");

        Directory.CreateDirectory(folder);

        foreach (var file in files)
        {
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            string fileName = Guid.NewGuid().ToString() + extension;

            string filePath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(filePath, FileMode.CreateNew))
            {
                await file.CopyToAsync(stream);
            }

            string mediaType;

            if (extension == ".mp4")
            {
                mediaType = "Video";
            }
            else
            {
                mediaType = "Image";
            }

            RecipeMedia media = new RecipeMedia
            {
                Url = "/uploads/recipes/" + fileName,
                MediaType = mediaType,
                Recipe = recipe
            };

            recipe.RecipeMedias.Add(media);
        }
    }

    private void DeleteMediaFile(RecipeMedia media)
    {
        if (media.MediaType == "Embed")
        {
            return;
        }

        string fileName = Path.GetFileName(media.Url);

        string filePath = Path.Combine(env.WebRootPath, "uploads", "recipes", fileName);

        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }

    private string? GetEmbedUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        string? videoId = null;

        if (uri.Host == "www.youtube.com" || uri.Host == "youtube.com")
        {
            if (uri.AbsolutePath == "/watch")
            {
                var query = QueryHelpers.ParseQuery(uri.Query);

                videoId = query["v"].ToString();
            }
            else if (uri.AbsolutePath.StartsWith("/embed/"))
            {
                videoId = uri.AbsolutePath.Substring(7);
            }
        }

        else if (uri.Host == "youtu.be")
        {
            videoId = uri.AbsolutePath.Trim('/');
        }

        if (videoId == null || !Regex.IsMatch(videoId, @"\A[A-Za-z0-9_-]{11}\z"))
        {
            return null;
        }

        return "https://www.youtube.com/embed/" + videoId;
    }

    private void AddEmbed(Recipe recipe, string embedUrl)
    {
        RecipeMedia media = new RecipeMedia
        {
            Url = embedUrl,
            MediaType = "Embed",
            Recipe = recipe
        };

        recipe.RecipeMedias.Add(media);
    }



}