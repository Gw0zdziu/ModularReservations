using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularReservations.Reservations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixTypoInCollumnInOutboxMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Attemps",
                schema: "reservations",
                table: "OutboxMessages",
                newName: "Attempts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Attempts",
                schema: "reservations",
                table: "OutboxMessages",
                newName: "Attemps");
        }
    }
}
