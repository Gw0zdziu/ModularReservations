using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularReservations.Reservations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixNameOfCollumnsInOutboxMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ErroRDate",
                schema: "reservations",
                table: "OutboxMessages",
                newName: "ErrorDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ErrorDate",
                schema: "reservations",
                table: "OutboxMessages",
                newName: "ErroRDate");
        }
    }
}
