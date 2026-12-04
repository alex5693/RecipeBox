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

            //preluare roluri
            var adminRole = context.Roles.First(r => r.Name == "Admin");

            var userRole = context.Roles.First(r => r.Name == "User");

            //cont admin testare 
            var environment = serviceProvider.GetRequiredService<IWebHostEnvironment>();

            if (environment.IsDevelopment() && !context.Users.Any(u => u.NormalizedEmail == "ADMIN@TEST.COM"))
            {
                var hasher = new PasswordHasher<ApplicationUser>();

                ApplicationUser admin = new ApplicationUser
                {
                    UserName = "admin@test.com",
                    Email = "admin@test.com",
                    NormalizedUserName = "ADMIN@TEST.COM",
                    NormalizedEmail = "ADMIN@TEST.COM",
                    EmailConfirmed = true,
                    SecurityStamp = Guid.NewGuid().ToString()
                };

                admin.PasswordHash = hasher.HashPassword(admin, "Admin1!");

                context.Users.Add(admin);

                //asociere cont cu rol admin
                context.UserRoles.Add(new IdentityUserRole<string>
                {
                    UserId = admin.Id,
                    RoleId = adminRole.Id
                });

                context.SaveChanges();
            }

            //atribuire rol user conturilor fara rol
            foreach (var user in context.Users.ToList())
            {
                if (!context.UserRoles.Any(ur => ur.UserId == user.Id))
                {
                    context.UserRoles.Add(new IdentityUserRole<string>
                    {
                        UserId = user.Id,
                        RoleId = userRole.Id
                    });
                }
            }

            context.SaveChanges();
        }
    }
}