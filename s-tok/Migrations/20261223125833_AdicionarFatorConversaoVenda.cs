using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace s_tok.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarFatorConversaoVenda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "FatorConversaoAplicado",
                table: "VendaItens",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FatorConversaoAplicado",
                table: "VendaItens");
        }
    }
}
