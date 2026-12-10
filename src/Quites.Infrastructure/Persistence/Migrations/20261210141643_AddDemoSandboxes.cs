using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quites.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoSandboxes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "demo_sandbox_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_demo_sandbox_id",
                table: "users",
                column: "demo_sandbox_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_users_demo_sandbox_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "demo_sandbox_id",
                table: "users");
        }
    }
}
