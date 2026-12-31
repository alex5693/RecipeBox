using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecipeBox.Data.Migrations
{
    /// <inheritdoc />
    public partial class Sprint3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "RecipeIngredients");

            migrationBuilder.Sql(@"
    IF COL_LENGTH('dbo.RecipeMedias', 'MediaUrl') IS NOT NULL
       AND COL_LENGTH('dbo.RecipeMedias', 'Url') IS NULL
    BEGIN
        EXEC sp_rename 'dbo.RecipeMedias.MediaUrl', 'Url', 'COLUMN';
    END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Url",
                table: "RecipeMedias",
                newName: "MediaUrl");

            migrationBuilder.AddColumn<string>(
                name: "Quantity",
                table: "RecipeIngredients",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
