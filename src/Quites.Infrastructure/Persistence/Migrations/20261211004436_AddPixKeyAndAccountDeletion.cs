using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quites.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPixKeyAndAccountDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "pix_key",
                table: "users",
                type: "character varying(77)",
                maxLength: 77,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_deleted",
                table: "users");

            migrationBuilder.DropColumn(
                name: "pix_key",
                table: "users");
        }
    }
}
