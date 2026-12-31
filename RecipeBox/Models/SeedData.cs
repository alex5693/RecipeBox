using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;

namespace RecipeBox.Models;

public static class SeedData
{
    public static void Initialize(IServiceProvider serviceProvider)
    {
        using (var context = new ApplicationDbContext(serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>()))
        {
            //creare roluri
            if (!context.Roles.Any(r => r.Name == "Admin"))
            {
                context.Roles.Add(new IdentityRole
                {
                    Name = "Admin",
                    NormalizedName = "ADMIN"
                });
            }

            if (!context.Roles.Any(r => r.Name == "User"))
            {
                context.Roles.Add(new IdentityRole
                {
                    Name = "User",
                    NormalizedName = "USER"
                });
            }

            context.SaveChanges();

            //date demonstrative

            //preluare roluri
            var adminRole = context.Roles.First(r => r.Name == "Admin");
            var userRole = context.Roles.First(r => r.Name == "User");

            //creare utilizatori
            var admin = AddUser(context, "admin@test.com", "Admin", "Test", "Admin1!", adminRole.Id);
            var user1 = AddUser(context, "user@test.com", "Ana", "Popescu", "User1!", userRole.Id);
            var user2 = AddUser(context, "user2@test.com", "Andrei", "Ionescu", "User2!", userRole.Id);

            //creare categorii
            var categories = new List<Category>
            {
                new Category { Name = "Mic dejun" },
                new Category { Name = "Fel principal" },
                new Category { Name = "Desert" }
            };

            foreach (var category in categories)
            {
                if (!context.Categories.Any(c => c.Name == category.Name))
                {
                    context.Categories.Add(category);
                }
            }

            context.SaveChanges();

            //preluare categorii
            var micDejun = context.Categories.First(c => c.Name == "Mic dejun");
            var felPrincipal = context.Categories.First(c => c.Name == "Fel principal");
            var desert = context.Categories.First(c => c.Name == "Desert");

            //creare retete
            AddRecipe(context,
                new Recipe
                {
                    Title = "Omleta cu cascaval",
                    Description = "Se bat 3 oua, se adauga 50 g de cascaval ras si se gatesc intr-o tigaie cu 20 g de unt.",
                    PreparationTime = 10,
                    Servings = 2,
                    CreatedAt = DateTime.Now,
                    UserId = user1.Id,
                    CategoryId = micDejun.Id
                },
                new List<string>
                {
                    "oua",
                    "cascaval",
                    "unt"
                },
                new List<string>
                {
                    "rapid",
                    "vegetarian"
                });

            AddRecipe(context,
                new Recipe
                {
                    Title = "Clatite cu banane",
                    Description = "Se paseaza 2 banane si se amesteca cu 2 oua, 100 g de faina si 150 ml de lapte. Clatitele se coc pe ambele parti.",
                    PreparationTime = 20,
                    Servings = 2,
                    CreatedAt = DateTime.Now,
                    UserId = user2.Id,
                    CategoryId = micDejun.Id
                },
                new List<string>
                {
                    "banane",
                    "oua",
                    "faina",
                    "lapte"
                },
                new List<string>
                {
                    "dulce",
                    "rapid"
                });

            AddRecipe(context,
                new Recipe
                {
                    Title = "Paste cu ciuperci",
                    Description = "Se fierb 300 g de paste. Se calesc 250 g de ciuperci cu 2 catei de usturoi, apoi se adauga 200 ml de smantana si pastele fierte.",
                    PreparationTime = 30,
                    Servings = 3,
                    CreatedAt = DateTime.Now,
                    UserId = user1.Id,
                    CategoryId = felPrincipal.Id
                },
                new List<string>
                {
                    "paste",
                    "ciuperci",
                    "smantana",
                    "usturoi"
                },
                new List<string>
                {
                    "vegetarian",
                    "cremos"
                });

            AddRecipe(context,
                new Recipe
                {
                    Title = "Sarmale",
                    Description = "Se amesteca 500 g de carne tocata cu 100 g de orez si 2 cepe. Compozitia se inveleste in foi de varza murata si se fierbe la foc mic.",
                    PreparationTime = 180,
                    Servings = 6,
                    CreatedAt = DateTime.Now,
                    UserId = user2.Id,
                    CategoryId = felPrincipal.Id
                },
                new List<string>
                {
                    "varza murata",
                    "carne tocata",
                    "orez",
                    "ceapa"
                },
                new List<string>
                {
                    "traditional",
                    "romanesc"
                });

            AddRecipe(context,
                new Recipe
                {
                    Title = "Negresa cu ciocolata",
                    Description = "Se topesc 150 g de unt si 200 g de ciocolata. Se adauga 3 oua, 150 g de zahar si 150 g de faina. Compozitia se coace la 180 de grade.",
                    PreparationTime = 45,
                    Servings = 8,
                    CreatedAt = DateTime.Now,
                    UserId = user1.Id,
                    CategoryId = desert.Id
                },
                new List<string>
                {
                    "faina",
                    "ciocolata",
                    "unt",
                    "oua",
                    "zahar"
                },
                new List<string>
                {
                    "dulce",
                    "ciocolata"
                });
        }
    }

    //creare utilizator si asociere cu rolul
    private static ApplicationUser AddUser(ApplicationDbContext context, string email, string firstName, string lastName, string password, string roleId)
    {
        var user = context.Users.FirstOrDefault(u => u.NormalizedEmail == email.ToUpper());

        if (user == null)
        {
            var hasher = new PasswordHasher<ApplicationUser>();

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                NormalizedUserName = email.ToUpper(),
                NormalizedEmail = email.ToUpper(),
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };

            user.PasswordHash = hasher.HashPassword(user, password);

            context.Users.Add(user);

            context.UserRoles.Add(new IdentityUserRole<string>
            {
                UserId = user.Id,
                RoleId = roleId
            });

            context.SaveChanges();
        }

        return user;
    }

    //creare reteta cu ingrediente si taguri
    private static void AddRecipe(ApplicationDbContext context, Recipe recipe, List<string> ingredients, List<string> tags)
    {
        if (context.Recipes.Any(r => r.Title == recipe.Title && r.UserId == recipe.UserId))
        {
            return;
        }

        context.Recipes.Add(recipe);

        //adaugare ingrediente
        foreach (string name in ingredients)
        {
            Ingredient? ingredient = context.Ingredients.FirstOrDefault(
                i => i.Name == name);

            if (ingredient == null)
            {
                ingredient = new Ingredient
                {
                    Name = name
                };

                context.Ingredients.Add(ingredient);
            }

            RecipeIngredient ri = new RecipeIngredient
            {
                Recipe = recipe,
                Ingredient = ingredient
            };

            recipe.RecipeIngredients.Add(ri);
        }

        //adaugare taguri
        foreach (string name in tags)
        {
            Tag? tag = context.Tags.FirstOrDefault(t => t.Name.ToLower() == name);

            if (tag == null)
            {
                tag = new Tag
                {
                    Name = name
                };

                context.Tags.Add(tag);
            }

            RecipeTag rt = new RecipeTag
            {
                Recipe = recipe,
                Tag = tag
            };

            recipe.RecipeTags.Add(rt);
        }

        context.SaveChanges();
    }
}