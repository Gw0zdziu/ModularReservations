using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModularReservations.Reservations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultValueForLimitAttempsInOutboxMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Error",
                schema: "reservations",
                table: "OutboxMessages",
                newName: "ErrorMessage");

            migrationBuilder.AlterColumn<int>(
                name: "LimitAttempts",
                schema: "reservations",
                table: "OutboxMessages",
                type: "int",
                nullable: false,
                defaultValue: 20,
                oldClrType: typeof(int),
                oldType: "int");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ErrorMessage",
                schema: "reservations",
                table: "OutboxMessages",
                newName: "Error");

            migrationBuilder.AlterColumn<int>(
                name: "LimitAttempts",
                schema: "reservations",
                table: "OutboxMessages",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 20);
        }
    }
}
