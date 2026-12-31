using Microsoft.AspNetCore.Mvc;
using RecipeBox.Models;
using System.Diagnostics;
using RecipeBox.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace RecipeBox.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext db;

        public HomeController(ApplicationDbContext context)
        {
            db = context;
        }


        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, string sort = "recent")
        {
            int pageSize = 6;

            IQueryable<Recipe> query = db.Recipes
                .Include(r => r.RecipeMedias)
                .Include(r => r.Votes);

            if (sort == "popular")
            {
                query = query
                    .OrderByDescending(r => r.Votes.Count)
                    .ThenByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id);
            }
            else
            {
                sort = "recent";
                query = query
                    .OrderByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id);
            }

            int totalRecipes = await query.CountAsync();

            int totalPages = (int)Math.Ceiling(
                (double)totalRecipes / pageSize);

            if (totalPages == 0)
            {
                totalPages = 1;
            }

            if (page < 1)
            {
                page = 1;
            }

            if (page > totalPages)
            {
                page = totalPages;
            }

            var recipes = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRecipes = totalRecipes;
            ViewBag.Sort = sort;

            return View(recipes);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Search(string? search, int page = 1, string sort = "recent")
        {
            search = search?.Trim() ?? "";
            IQueryable<Recipe> query = db.Recipes
                .Include(r => r.RecipeMedias)
                .Include(r => r.Votes);

            if (search != "")
            {
                List<int> recipeIds = await db.Recipes
                    .Where(r => r.Title.Contains(search)
                        || r.Description.Contains(search)
                        || r.Category.Name.Contains(search))
                    .Select(r => r.Id)
                    .ToListAsync();

                List<int> ingredientRecipeIds = await db.RecipeIngredients
                    .Where(ri => ri.Ingredient.Name.Contains(search))
                    .Select(ri => ri.RecipeId)
                    .ToListAsync();

                List<int> mergedIds = recipeIds
                    .Union(ingredientRecipeIds)
                    .ToList();

                query = query.Where(r => mergedIds.Contains(r.Id));
            }

            if (sort == "popular")
            {
                query = query
                    .OrderByDescending(r => r.Votes.Count)
                    .ThenByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id);
            }
            else
            {
                sort = "recent";
                query = query
                    .OrderByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id);
            }

            int pageSize = 6;

            int totalRecipes = await query.CountAsync();

            int totalPages = (int)Math.Ceiling(
                (double)totalRecipes / pageSize);

            if (totalPages == 0)
            {
                totalPages = 1;
            }

            if (page < 1)
            {
                page = 1;
            }

            if (page > totalPages)
            {
                page = totalPages;
            }

            var recipes = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.SearchString = search;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRecipes = totalRecipes;
            ViewBag.Sort = sort;

            return View(recipes);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
