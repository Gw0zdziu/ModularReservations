using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularReservations.Reservations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttempsLimitErrorColumnsToOutboxMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Attempts",
                schema: "reservations",
                table: "OutboxMessages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ErroRDate",
                schema: "reservations",
                table: "OutboxMessages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Error",
                schema: "reservations",
                table: "OutboxMessages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LimitAttempts",
                schema: "reservations",
                table: "OutboxMessages",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Attempts",
                schema: "reservations",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "ErroRDate",
                schema: "reservations",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "Error",
                schema: "reservations",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "LimitAttempts",
                schema: "reservations",
                table: "OutboxMessages");
        }
    }
}
