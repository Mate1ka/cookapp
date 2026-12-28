using CookApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CookApp.Infrastructure;

/// <summary>Данные приложения в PostgreSQL.</summary>
public sealed class CookAppDbContext(DbContextOptions<CookAppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();
    public DbSet<PurchaseOption> PurchaseOptions => Set<PurchaseOption>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<RecipeStep> RecipeSteps => Set<RecipeStep>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUsers(modelBuilder);
        ConfigureProducts(modelBuilder);
        ConfigureRecipes(modelBuilder);
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<User>();
        users.ToTable("Users", table =>
        {
            table.HasCheckConstraint("CK_Users_Role", """ "Role" IN ('User', 'Admin') """);
            table.HasCheckConstraint("CK_Users_Required", """
                btrim("Email") <> '' AND btrim("DisplayName") <> '' AND btrim("PasswordHash") <> ''
                """);
        });
        users.Property(x => x.Email).HasMaxLength(254);
        users.Property<string>("NormalizedEmail").HasMaxLength(254)
            .HasComputedColumnSql("""lower(btrim("Email"))""", stored: true);
        users.HasIndex("NormalizedEmail").IsUnique();
        users.Property(x => x.PasswordHash).HasMaxLength(512);
        users.Property(x => x.DisplayName).HasMaxLength(100);
        users.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);

        var tokens = modelBuilder.Entity<RefreshToken>();
        tokens.ToTable("RefreshTokens", table =>
            table.HasCheckConstraint("CK_RefreshTokens_TokenHash", """btrim("TokenHash") <> ''"""));
        tokens.Property(x => x.TokenHash).HasMaxLength(512);
        tokens.HasIndex(x => x.TokenHash).IsUnique();
        tokens.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        var logs = modelBuilder.Entity<AdminAuditLog>();
        logs.ToTable("AdminAuditLogs", table =>
            table.HasCheckConstraint("CK_AdminAuditLogs_Required", """btrim("Action") <> '' AND btrim("EntityType") <> ''"""));
        logs.Property(x => x.Action).HasMaxLength(128);
        logs.Property(x => x.EntityType).HasMaxLength(128);
        logs.Property(x => x.DetailsJson).HasColumnType("jsonb");
        logs.HasOne<User>().WithMany().HasForeignKey(x => x.AdminId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureProducts(ModelBuilder modelBuilder)
    {
        var products = modelBuilder.Entity<Product>();
        products.ToTable("Products", table =>
        {
            table.HasCheckConstraint("CK_Products_Name", """btrim("Name") <> '' AND btrim("NormalizedName") <> ''""");
            table.HasCheckConstraint("CK_Products_BaseUnit", """ "BaseUnit" IN ('Gram', 'Milliliter', 'Piece') """);
            table.HasCheckConstraint("CK_Products_ApprovalStatus", """
                "ApprovalStatus" = 'Approved' OR ("ApprovalStatus" = 'Pending' AND "ProposedById" IS NOT NULL)
                """);
        });
        products.Property(x => x.Name).HasMaxLength(120);
        products.Property(x => x.NormalizedName).HasMaxLength(120);
        products.Property(x => x.BaseUnit).HasConversion<string>().HasMaxLength(16);
        products.Property(x => x.ApprovalStatus).HasConversion<string>().HasMaxLength(16);
        products.HasIndex(x => new { x.NormalizedName, x.BaseUnit }).IsUnique();
        products.HasOne<User>().WithMany().HasForeignKey(x => x.ProposedById).OnDelete(DeleteBehavior.Restrict);

        var prices = modelBuilder.Entity<ProductPrice>();
        prices.ToTable("ProductPrices", table =>
        {
            table.HasCheckConstraint("CK_ProductPrices_Required", """
                btrim("Source") <> '' AND btrim("SourceItem") <> '' AND btrim("City") <> '' AND btrim("Unit") <> ''
                """);
            table.HasCheckConstraint("CK_ProductPrices_UnitQuantity", """ "UnitQuantity" > 0 AND "UnitQuantity" <> 'NaN' """);
            table.HasCheckConstraint("CK_ProductPrices_Price", """ "Price" > 0 AND "Price" <> 'NaN' """);
            table.HasCheckConstraint("CK_ProductPrices_AdjustedPrice", """ "AdjustedPrice" > 0 AND "AdjustedPrice" <> 'NaN' """);
        });
        prices.Property(x => x.Source).HasMaxLength(100);
        prices.Property(x => x.SourceItem).HasMaxLength(300);
        prices.Property(x => x.City).HasMaxLength(120);
        prices.Property(x => x.Unit).HasMaxLength(50);
        prices.Property(x => x.UnitQuantity).HasPrecision(18, 3);
        prices.Property(x => x.Price).HasPrecision(18, 6);
        prices.Property(x => x.AdjustedPrice).HasPrecision(18, 6);
        prices.HasIndex(x => new { x.Source, x.SourceItem, x.City, x.Period }).IsUnique();
        prices.HasIndex(x => new { x.ProductId, x.City, x.Period });
        prices.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);

        var options = modelBuilder.Entity<PurchaseOption>();
        options.ToTable("PurchaseOptions", table =>
            table.HasCheckConstraint("CK_PurchaseOptions_Quantities", """
                ("PackQuantity" IS NOT NULL AND "PackQuantity" > 0 AND "PackQuantity" <> 'NaN'
                    AND "MinQuantity" IS NULL AND "SaleStep" IS NULL)
                OR ("PackQuantity" IS NULL
                    AND "MinQuantity" IS NOT NULL AND "MinQuantity" > 0 AND "MinQuantity" <> 'NaN'
                    AND "SaleStep" IS NOT NULL AND "SaleStep" > 0 AND "SaleStep" <> 'NaN')
                """));
        options.Property(x => x.PackQuantity).HasPrecision(18, 3);
        options.Property(x => x.MinQuantity).HasPrecision(18, 3);
        options.Property(x => x.SaleStep).HasPrecision(18, 3);
        options.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureRecipes(ModelBuilder modelBuilder)
    {
        var recipes = modelBuilder.Entity<Recipe>();
        recipes.ToTable("Recipes", table =>
        {
            table.HasCheckConstraint("CK_Recipes_Title", """btrim("Title") <> ''""");
            table.HasCheckConstraint("CK_Recipes_Servings", """ "Servings" BETWEEN 1 AND 100 """);
            table.HasCheckConstraint("CK_Recipes_CookingTimeMinutes", """ "CookingTimeMinutes" BETWEEN 1 AND 1440 """);
            table.HasCheckConstraint("CK_Recipes_Visibility", """ "Visibility" IN ('Private', 'Public') """);
            table.HasCheckConstraint("CK_Recipes_ModerationStatus", """ "ModerationStatus" IN ('Visible', 'Hidden') """);
        });
        recipes.Property(x => x.Title).HasMaxLength(200);
        recipes.Property(x => x.Description).HasMaxLength(2000);
        recipes.Property(x => x.CoverImagePath).HasMaxLength(2048);
        recipes.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(16);
        recipes.Property(x => x.ModerationStatus).HasConversion<string>().HasMaxLength(16);
        recipes.HasIndex(x => new { x.Visibility, x.ModerationStatus });
        recipes.HasOne<User>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Cascade);

        var ingredients = modelBuilder.Entity<RecipeIngredient>();
        ingredients.ToTable("RecipeIngredients", table =>
            table.HasCheckConstraint("CK_RecipeIngredients_Quantity", """ "Quantity" > 0 AND "Quantity" <= 1000000 """));
        ingredients.Property(x => x.Id).ValueGeneratedNever();
        ingredients.Property(x => x.Quantity).HasPrecision(18, 3);
        ingredients.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        recipes.HasMany(x => x.Ingredients).WithOne().HasForeignKey(x => x.RecipeId).OnDelete(DeleteBehavior.Cascade);

        var steps = modelBuilder.Entity<RecipeStep>();
        steps.ToTable("RecipeSteps", table =>
        {
            table.HasCheckConstraint("CK_RecipeSteps_Position", """ "Position" > 0 """);
            table.HasCheckConstraint("CK_RecipeSteps_Text", """btrim("Text") <> ''""");
        });
        steps.HasKey(x => new { x.RecipeId, x.Position });
        steps.Property(x => x.Text).HasMaxLength(2000);
        recipes.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.RecipeId).OnDelete(DeleteBehavior.Cascade);

        // Update и Publish проверяют весь состав, включая статус каждого продукта.
        recipes.Navigation(x => x.Ingredients).AutoInclude();
        ingredients.Navigation(x => x.Product).AutoInclude();
        recipes.Navigation(x => x.Steps).AutoInclude();
    }
}
