using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MposApi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFloorTicketFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TableNumber",
                table: "Orders",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TicketNumber",
                table: "Orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidQuantity",
                table: "OrderLines",
                type: "numeric(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TableNumber",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TicketNumber",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PaidQuantity",
                table: "OrderLines");
        }
    }
}
