using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace s_tok.Migrations
{
    /// <inheritdoc />
    public partial class CriarPontosVendaESaldoContinuo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FundoEntregueEm",
                table: "CaixaSessoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoDivergenciaAbertura",
                table: "CaixaSessoes",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PontoVendaId",
                table: "CaixaSessoes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsavelEntregaIdentityUserId",
                table: "CaixaSessoes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SaldoAnteriorConferido",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SaldoAnteriorEsperado",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorFundoConferido",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorFundoEntregue",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "PontosVenda",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LojaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Codigo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Ativo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PontosVenda", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PontosVenda_Lojas_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Lojas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_PontoVendaId",
                table: "CaixaSessoes",
                column: "PontoVendaId",
                unique: true,
                filter: "\"PontoVendaId\" IS NOT NULL AND \"FechadoEm\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_PontoVendaId_AbertoEm",
                table: "CaixaSessoes",
                columns: new[] { "PontoVendaId", "AbertoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_ResponsavelEntregaIdentityUserId",
                table: "CaixaSessoes",
                column: "ResponsavelEntregaIdentityUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PontosVenda_LojaId_Ativo",
                table: "PontosVenda",
                columns: new[] { "LojaId", "Ativo" });

            migrationBuilder.CreateIndex(
                name: "IX_PontosVenda_LojaId_Codigo",
                table: "PontosVenda",
                columns: new[] { "LojaId", "Codigo" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CaixaSessoes_AspNetUsers_ResponsavelEntregaIdentityUserId",
                table: "CaixaSessoes",
                column: "ResponsavelEntregaIdentityUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CaixaSessoes_PontosVenda_PontoVendaId",
                table: "CaixaSessoes",
                column: "PontoVendaId",
                principalTable: "PontosVenda",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CaixaSessoes_AspNetUsers_ResponsavelEntregaIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropForeignKey(
                name: "FK_CaixaSessoes_PontosVenda_PontoVendaId",
                table: "CaixaSessoes");

            migrationBuilder.DropTable(
                name: "PontosVenda");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_PontoVendaId",
                table: "CaixaSessoes");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_PontoVendaId_AbertoEm",
                table: "CaixaSessoes");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_ResponsavelEntregaIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "FundoEntregueEm",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "MotivoDivergenciaAbertura",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "PontoVendaId",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "ResponsavelEntregaIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "SaldoAnteriorConferido",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "SaldoAnteriorEsperado",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "ValorFundoConferido",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "ValorFundoEntregue",
                table: "CaixaSessoes");
        }
    }
}
