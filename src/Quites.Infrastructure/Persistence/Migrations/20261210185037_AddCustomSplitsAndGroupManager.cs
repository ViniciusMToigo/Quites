using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Quites.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomSplitsAndGroupManager : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_groups_users_created_by_user_id",
                table: "groups");

            migrationBuilder.RenameColumn(
                name: "created_by_user_id",
                table: "groups",
                newName: "owner_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_groups_created_by_user_id",
                table: "groups",
                newName: "ix_groups_owner_user_id");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "group_members",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            // Existing members: the manager joined when the group was created, the others now.
            migrationBuilder.Sql(
                """
                UPDATE group_members m SET created_at = g.created_at
                FROM groups g
                WHERE g.id = m.group_id AND g.owner_user_id = m.user_id;
                """);

            migrationBuilder.AddColumn<string>(
                name: "split_method",
                table: "expenses",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Equal");

            migrationBuilder.AddColumn<decimal>(
                name: "value",
                table: "expense_shares",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "fk_groups_users_owner_user_id",
                table: "groups",
                column: "owner_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_groups_users_owner_user_id",
                table: "groups");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "group_members");

            migrationBuilder.DropColumn(
                name: "split_method",
                table: "expenses");

            migrationBuilder.DropColumn(
                name: "value",
                table: "expense_shares");

            migrationBuilder.RenameColumn(
                name: "owner_user_id",
                table: "groups",
                newName: "created_by_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_groups_owner_user_id",
                table: "groups",
                newName: "ix_groups_created_by_user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_groups_users_created_by_user_id",
                table: "groups",
                column: "created_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
