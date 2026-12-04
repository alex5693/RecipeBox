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

        //constructor
        public HomeController(ApplicationDbContext context)
        {
            db = context;
        }


        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            int pageSize = 6;

            int totalRecipes = await db.Recipes.CountAsync();

            int totalPages = (int)Math.Ceiling((double)totalRecipes / pageSize);

            //validare pagina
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

            var recipes = await db.Recipes
                .Include(r => r.RecipeMedias)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRecipes = totalRecipes;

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
