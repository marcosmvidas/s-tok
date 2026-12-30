using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace s_tok.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarIdempotenciaVenda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ChaveIdempotencia",
                table: "Vendas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CaixaSessaoId",
                table: "MovimentacoesCaixa",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vendas_LojaId_ChaveIdempotencia",
                table: "Vendas",
                columns: new[] { "LojaId", "ChaveIdempotencia" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vendas_LojaId_ChaveIdempotencia",
                table: "Vendas");

            migrationBuilder.DropColumn(
                name: "ChaveIdempotencia",
                table: "Vendas");

            migrationBuilder.AlterColumn<int>(
                name: "CaixaSessaoId",
                table: "MovimentacoesCaixa",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");
        }
    }
}
