using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace s_tok.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarRetiradaESaldoRemanescenteCaixa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MotivoRetiradaFechamento",
                table: "CaixaSessoes",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SaldoRemanescenteGaveta",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorRetiradoFechamento",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MotivoRetiradaFechamento",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "SaldoRemanescenteGaveta",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "ValorRetiradoFechamento",
                table: "CaixaSessoes");
        }
    }
}
