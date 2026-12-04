using RecipeBox.Data;
using RecipeBox.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace RecipeBox.Controllers;


[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext db;

    public CategoriesController(ApplicationDbContext context)
    {
        db = context;
    }

    //afisare categorii
    public async Task<IActionResult> Index()
    {
        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }

        var categories = await (from category in db.Categories
                                orderby category.Name
                                select category).ToListAsync();

        ViewBag.Categories = categories;

        return View();
    }

    //afisare formular adaugare
    public IActionResult New()
    {
        return View();
    }

    //adaugare categorie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(Category requestCategory)
    {
        if (ModelState.IsValid)
        {
            Category category = new Category();

            category.Name = requestCategory.Name;

            db.Categories.Add(category);
            await db.SaveChangesAsync();

            TempData["message"] = "Categoria a fost adaugata";

            return RedirectToAction("Index");
        }
        else
        {
            return View(requestCategory);
        }
    }

    //afisare formular de editare
    public async Task<IActionResult> Edit(int id)
    {
        var category = await db.Categories.FindAsync(id);

        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    //salvare modificari
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category requestCategory)
    {
        var category = await db.Categories.FindAsync(id);

        if (category is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            category.Name = requestCategory.Name;

            await db.SaveChangesAsync();

            TempData["message"] = "Categoria a fost modificata";

            return RedirectToAction("Index");
        }
        else
        {
            requestCategory.Id = id;

            return View(requestCategory);
        }
    }

    //stergere categorie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.FindAsync(id);

        if (category is null)
        {
            return NotFound();
        }

        //verifica daca exista retete in categorie
        var recipe = await (from r in db.Recipes
                            where r.CategoryId == id
                            select r).FirstOrDefaultAsync();

        if (recipe != null)
        {
            TempData["message"] = "Categoria nu poate fi stearsa deoarece contine retete";

            return RedirectToAction("Index");
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync();

        TempData["message"] = "Categoria a fost stearsa";

        return RedirectToAction("Index");
    }
}