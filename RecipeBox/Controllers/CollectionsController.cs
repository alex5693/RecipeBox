using RecipeBox.Data;
using RecipeBox.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace RecipeBox.Controllers;

[Authorize(Roles = "User,Admin")]
public class CollectionsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> userManager;

    public CollectionsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        db = context;
        this.userManager = userManager;
    }

    //afisare colectii utilizator
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User);

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.MessageType = TempData["messageType"];
        }

        var collections = await (from collection in db.Collections
                                 where collection.UserId == userId
                                 orderby collection.Name
                                 select collection).ToListAsync();

        ViewBag.Collections = collections;

        return View();
    }

    //afisare colectie
    [AllowAnonymous]
    public async Task<IActionResult> Show(int id)
    {
        var collection = await db.Collections.FindAsync(id);

        if (collection is null)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User);

        if (!collection.IsPublic && collection.UserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var recipes = await (from cr in db.CollectionRecipes
                             join r in db.Recipes
                             on cr.RecipeId equals r.Id
                             where cr.CollectionId == id
                             select r).ToListAsync();

        ViewBag.Recipes = recipes;
        ViewBag.IsOwner = collection.UserId == userId;

        return View(collection);
    }

    //formular adaugare
    public IActionResult New()
    {
        return View();
    }

    //adaugare colectie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(CollectionInputModel requestCollection)
    {
        //regula validare pentru nume colectie
        if (ModelState.IsValid)
        {
            Collection collection = new Collection();

            collection.Name = requestCollection.Name;
            collection.IsPublic = requestCollection.IsPublic;
            collection.UserId = userManager.GetUserId(User)!;

            db.Collections.Add(collection);
            await db.SaveChangesAsync();

            TempData["message"] = "Colectia a fost adaugata";
            TempData["messageType"] = "alert-success";

            return RedirectToAction("Index");
        }
        else
        {
            return View(requestCollection);
        }
    }

    //formular editare
    public async Task<IActionResult> Edit(int id)
    {
        var collection = await db.Collections.FindAsync(id);

        if (collection is null)
        {
            return NotFound();
        }

        if (collection.UserId != userManager.GetUserId(User))
        {
            TempData["message"] = "Nu ai dreptul sa editezi aceasta colectie";
            TempData["messageType"] = "alert-danger";

            return RedirectToAction("Index");
        }

        CollectionInputModel model = new CollectionInputModel();

        model.Name = collection.Name;
        model.IsPublic = collection.IsPublic;

        ViewBag.CollectionId = id;

        return View(model);
    }

    //salvare modificari
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CollectionInputModel requestCollection)
    {
        var collection = await db.Collections.FindAsync(id);

        if (collection is null)
        {
            return NotFound();
        }

        if (collection.UserId != userManager.GetUserId(User))
        {
            TempData["message"] = "Nu ai dreptul sa editezi aceasta colectie";
            TempData["messageType"] = "alert-danger";

            return RedirectToAction("Index");
        }

        if (ModelState.IsValid)
        {
            collection.Name = requestCollection.Name;
            collection.IsPublic = requestCollection.IsPublic;

            await db.SaveChangesAsync();

            TempData["message"] = "Colectia a fost modificata";
            TempData["messageType"] = "alert-success";

            return RedirectToAction("Index");
        }
        else
        {
            ViewBag.CollectionId = id;

            return View(requestCollection);
        }
    }

    //stergere colectie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var collection = await db.Collections.FindAsync(id);

        if (collection is null)
        {
            return NotFound();
        }

        if (collection.UserId != userManager.GetUserId(User))
        {
            TempData["message"] = "Nu ai dreptul sa stergi aceasta colectie";
            TempData["messageType"] = "alert-danger";

            return RedirectToAction("Index");
        }

        db.Collections.Remove(collection);
        await db.SaveChangesAsync();

        TempData["message"] = "Colectia a fost stearsa";
        TempData["messageType"] = "alert-success";

        return RedirectToAction("Index");
    }

    //afisare formular pentru salvarea unei retete
    public async Task<IActionResult> AddRecipe(int recipeId)
    {
        var recipe = await db.Recipes.FindAsync(recipeId);

        if (recipe is null)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User);

        var collections = await (from c in db.Collections
                                 where c.UserId == userId
                                 orderby c.Name
                                 select c).ToListAsync();

        ViewBag.Collections = collections;

        return View(recipe);
    }

    //adaugarea retetei in colectie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRecipe(int recipeId, int collectionId)
    {
        var recipe = await db.Recipes.FindAsync(recipeId);
        var collection = await db.Collections.FindAsync(collectionId);

        if (recipe is null || collection is null)
        {
            return NotFound();
        }

        if (collection.UserId != userManager.GetUserId(User))
        {
            TempData["message"] = "Nu ai dreptul sa adaugi retete in aceasta colectie";
            TempData["messageType"] = "alert-danger";

            return RedirectToAction("Index");
        }

        var existingRecipe = await db.CollectionRecipes.FindAsync(collectionId, recipeId);

        if (existingRecipe != null)
        {
            TempData["message"] = "Reteta exista deja in aceasta colectie";
            TempData["messageType"] = "alert-danger";

            return RedirectToAction("Show", new { id = collectionId });
        }

        CollectionRecipe collectionRecipe = new CollectionRecipe();

        collectionRecipe.CollectionId = collectionId;
        collectionRecipe.RecipeId = recipeId;

        db.CollectionRecipes.Add(collectionRecipe);
        await db.SaveChangesAsync();

        TempData["message"] = "Reteta a fost adaugata in colectie";
        TempData["messageType"] = "alert-success";

        return RedirectToAction("Show", new { id = collectionId });
    }

    //eliminarea unei retete din colectie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveRecipe(int collectionId, int recipeId)
    {
        var collection = await db.Collections.FindAsync(collectionId);

        if (collection is null)
        {
            return NotFound();
        }

        if (collection.UserId != userManager.GetUserId(User))
        {
            TempData["message"] = "Nu ai dreptul sa elimini retete din aceasta colectie";
            TempData["messageType"] = "alert-danger";

            return RedirectToAction("Index");
        }

        var collectionRecipe = await db.CollectionRecipes.FindAsync(collectionId, recipeId);

        if (collectionRecipe is null)
        {
            return NotFound();
        }

        db.CollectionRecipes.Remove(collectionRecipe);
        await db.SaveChangesAsync();

        TempData["message"] = "Reteta a fost eliminata din colectie";
        TempData["messageType"] = "alert-success";

        return RedirectToAction("Show", new { id = collectionId });
    }
}