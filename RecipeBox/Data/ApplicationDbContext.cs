using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Models;

namespace RecipeBox.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Recipe> Recipes { get; set; }

    public DbSet<Category> Categories { get; set; }

    public DbSet<Ingredient> Ingredients { get; set; }

    public DbSet<Tag> Tags { get; set; }

    public DbSet<Comment> Comments { get; set; }

    public DbSet<RecipeMedia> RecipeMedias { get; set; }

    public DbSet<Collection> Collections { get; set; }

    public DbSet<Vote> Votes { get; set; }

    public DbSet<RecipeIngredient> RecipeIngredients { get; set; }

    public DbSet<RecipeTag> RecipeTags { get; set; }

    public DbSet<CollectionRecipe> CollectionRecipes { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        //ApplicationUser - Recipe
        modelBuilder.Entity<Recipe>()
            .HasOne(r => r.User)
            .WithMany(u => u.Recipes)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        //Category - Recipe
        modelBuilder.Entity<Recipe>()
            .HasOne(r => r.Category)
            .WithMany(c => c.Recipes)
            .HasForeignKey(r => r.CategoryId);

        //ApplicationUser - Comment
        modelBuilder.Entity<Comment>()
            .HasOne(c => c.User)
            .WithMany(u => u.Comments)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        //Recipe - Comment
        modelBuilder.Entity<Comment>()
            .HasOne(c => c.Recipe)
            .WithMany(r => r.Comments)
            .HasForeignKey(c => c.RecipeId);

        //ApplicationUser - Collection
        modelBuilder.Entity<Collection>()
            .HasOne(c => c.User)
            .WithMany(u => u.Collections)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        //Recipe - RecipeMedia
        modelBuilder.Entity<RecipeMedia>()
            .HasOne(rm => rm.Recipe)
            .WithMany(r => r.RecipeMedias)
            .HasForeignKey(rm => rm.RecipeId);

        //Vote
        modelBuilder.Entity<Vote>()
            .HasKey(v => new { v.UserId, v.RecipeId });

        modelBuilder.Entity<Vote>()
            .HasOne(v => v.User)
            .WithMany(u => u.Votes)
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Vote>()
            .HasOne(v => v.Recipe)
            .WithMany(r => r.Votes)
            .HasForeignKey(v => v.RecipeId);

        //RecipeIngredient
        modelBuilder.Entity<RecipeIngredient>()
            .HasKey(ri => new { ri.RecipeId, ri.IngredientId });

        modelBuilder.Entity<RecipeIngredient>()
            .HasOne(ri => ri.Recipe)
            .WithMany(r => r.RecipeIngredients)
            .HasForeignKey(ri => ri.RecipeId);

        modelBuilder.Entity<RecipeIngredient>()
            .HasOne(ri => ri.Ingredient)
            .WithMany(i => i.RecipeIngredients)
            .HasForeignKey(ri => ri.IngredientId);

        //RecipeTag
        modelBuilder.Entity<RecipeTag>()
            .HasKey(rt => new { rt.RecipeId, rt.TagId });

        modelBuilder.Entity<RecipeTag>()
            .HasOne(rt => rt.Recipe)
            .WithMany(r => r.RecipeTags)
            .HasForeignKey(rt => rt.RecipeId);

        modelBuilder.Entity<RecipeTag>()
            .HasOne(rt => rt.Tag)
            .WithMany(t => t.RecipeTags)
            .HasForeignKey(rt => rt.TagId);

        //CollectionRecipe
        modelBuilder.Entity<CollectionRecipe>()
            .HasKey(cr => new { cr.CollectionId, cr.RecipeId });

        modelBuilder.Entity<CollectionRecipe>()
            .HasOne(cr => cr.Collection)
            .WithMany(c => c.CollectionRecipes)
            .HasForeignKey(cr => cr.CollectionId);

        modelBuilder.Entity<CollectionRecipe>()
            .HasOne(cr => cr.Recipe)
            .WithMany(r => r.CollectionRecipes)
            .HasForeignKey(cr => cr.RecipeId);
    }
}