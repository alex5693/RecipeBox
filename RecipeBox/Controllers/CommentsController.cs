using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;

namespace RecipeBox.Controllers;

public class CommentsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CommentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        db = context;
        _userManager = userManager;
    }

    //create POST
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int recipeId, [Bind("Content")] Comment comment)
    {
        if (!await db.Recipes.AnyAsync(r => r.Id == recipeId))
        {
            return NotFound();
        }

        ModelState.Remove("User");
        ModelState.Remove("UserId");
        ModelState.Remove("Recipe");

        if (ModelState.IsValid)
        {
            comment.UserId = _userManager.GetUserId(User)!;
            comment.RecipeId = recipeId;
            comment.CreatedAt = DateTime.Now;
            comment.Content = comment.Content.Trim();

            db.Comments.Add(comment);

            await db.SaveChangesAsync();
        }
        else
        {
            TempData["CommentError"] = "Introduceti un comentariu valid";
        }

        return RedirectToAction("Show", "Recipes", new { id = recipeId });
    }

    //edit GET
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Comment? comment = await db.Comments.FindAsync(id);

        if (comment == null)
        {
            return NotFound();
        }

        if (comment.UserId != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        return View(comment);
    }

    //edit POST
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Content")] Comment requestComment)
    {
        Comment? comment = await db.Comments.FindAsync(id);

        if (comment == null)
        {
            return NotFound();
        }

        if (comment.UserId != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        ModelState.Remove("User");
        ModelState.Remove("UserId");
        ModelState.Remove("Recipe");

        if (ModelState.IsValid)
        {
            comment.Content = requestComment.Content.Trim();

            await db.SaveChangesAsync();

            return RedirectToAction("Show", "Recipes", new { id = comment.RecipeId });
        }

        requestComment.Id = id;
        requestComment.RecipeId = comment.RecipeId;

        return View(requestComment);
    }

    //delete GET
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        Comment? comment = await db.Comments.FindAsync(id);

        if (comment == null)
        {
            return NotFound();
        }

        if (comment.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        return View(comment);
    }

    //deleteconfirmed POST
    [Authorize]
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        Comment? comment = await db.Comments.FindAsync(id);

        if (comment == null)
        {
            return NotFound();
        }

        if (comment.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        int recipeId = comment.RecipeId;

        db.Comments.Remove(comment);

        await db.SaveChangesAsync();

        return RedirectToAction("Show", "Recipes", new { id = recipeId });
    }
}