using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quites.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Groups created before currencies existed were all in Brazilian reais.
            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "groups",
                type: "character(3)",
                fixedLength: true,
                maxLength: 3,
                nullable: false,
                defaultValue: "BRL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "currency",
                table: "groups");
        }
    }
}
