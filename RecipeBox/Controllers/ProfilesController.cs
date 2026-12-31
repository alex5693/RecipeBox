using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;

namespace RecipeBox.Controllers;

public class ProfilesController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment env;

    public ProfilesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment)
    {
        db = context;
        _userManager = userManager;
        env = environment;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Show(string id)
    {
        ApplicationUser? user = await db.Users
            .Include(u => u.Recipes)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return NotFound();
        }

        ViewBag.PublicCollections = await db.Collections
            .Where(c => c.UserId == id && c.IsPublic)
            .Include(c => c.CollectionRecipes)
                .ThenInclude(cr => cr.Recipe)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(user);
    }

    //edit GET
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        ApplicationUser? user = await db.Users.FindAsync(id);

        if (user == null)
        {
            return NotFound();
        }

        if (user.Id != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        return View(user);
    }

    //edit POST
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind("FirstName,LastName,About")] ApplicationUser requestUser, IFormFile? image)
    {
        ApplicationUser? user = await db.Users.FindAsync(id);

        if (user == null)
        {
            return NotFound();
        }

        if (user.Id != _userManager.GetUserId(User))
        {
            return Forbid();
        }

        //validarea imaginii
        if (image != null)
        {
            string extension = Path.GetExtension(image.FileName)
                .ToLowerInvariant();

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };

            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("image", "Fisierul trebuie sa fie o imagine JPG, JPEG sau PNG");
            }

            if (image.Length == 0 || image.Length > 10 * 1024 * 1024)
            {
                ModelState.AddModelError("image", "Imaginea trebuie sa aiba maximum 10 MB si sa nu fie goala");
            }
        }

        if (ModelState.IsValid)
        {
            user.FirstName = requestUser.FirstName;
            user.LastName = requestUser.LastName;
            user.About = requestUser.About;

            //salvarea imaginii
            if (image != null)
            {
                string folder = Path.Combine(env.WebRootPath, "uploads", "profiles");

                Directory.CreateDirectory(folder);

                string extension = Path.GetExtension(image.FileName).ToLowerInvariant();

                string fileName = Guid.NewGuid().ToString() + extension;

                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.CreateNew))
                {
                    await image.CopyToAsync(stream);
                }

                user.ProfileImage = "/uploads/profiles/" + fileName;
            }

            IdentityResult result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                return RedirectToAction("Show", new { id = user.Id });
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        requestUser.Id = id;

        return View(requestUser);
    }
}