using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddConfigurationConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConcurrencyToken",
                table: "Configurations",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            // Existing rows need a real token, otherwise Base rejects every update or delete of them.
            migrationBuilder.Sql(
                "UPDATE \"Configurations\" SET \"ConcurrencyToken\" = replace(gen_random_uuid()::text, '-', '') " +
                "WHERE \"ConcurrencyToken\" = '';");

            migrationBuilder.UpdateData(
                table: "Configurations",
                keyColumn: "Id",
                keyValue: new Guid("5b0f3c1e-6a43-4d55-9a3e-2f7c0d1e9a01"),
                column: "ConcurrencyToken",
                value: "built-in-classical");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConcurrencyToken",
                table: "Configurations");
        }
    }
}
