using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clientes.API.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerPriceTier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PriceTier",
                table: "Customers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Detal");

            migrationBuilder.Sql("""
                UPDATE Customers
                SET PriceTier = 'Detal'
                WHERE PriceTier IS NULL
                   OR LTRIM(RTRIM(PriceTier)) = ''
                   OR PriceTier NOT IN ('Detal', 'Mayor', 'Especial');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceTier",
                table: "Customers");
        }
    }
}
