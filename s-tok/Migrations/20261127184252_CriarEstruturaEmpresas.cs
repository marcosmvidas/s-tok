using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace s_tok.Migrations
{
    /// <inheritdoc />
    public partial class CriarEstruturaEmpresas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmpresaId",
                table: "Lojas",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Empresas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PessoaId = table.Column<int>(type: "INTEGER", nullable: false),
                    NomeFantasia = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                    InscricaoEstadual = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    InscricaoMunicipal = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                    EmpresaMatrizId = table.Column<int>(type: "INTEGER", nullable: true),
                    Ativa = table.Column<bool>(type: "INTEGER", nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empresas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Empresas_Empresas_EmpresaMatrizId",
                        column: x => x.EmpresaMatrizId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Empresas_Pessoas_PessoaId",
                        column: x => x.PessoaId,
                        principalTable: "Pessoas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Lojas_EmpresaId",
                table: "Lojas",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_Empresas_EmpresaMatrizId",
                table: "Empresas",
                column: "EmpresaMatrizId");

            migrationBuilder.CreateIndex(
                name: "IX_Empresas_PessoaId",
                table: "Empresas",
                column: "PessoaId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Lojas_Empresas_EmpresaId",
                table: "Lojas",
                column: "EmpresaId",
                principalTable: "Empresas",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lojas_Empresas_EmpresaId",
                table: "Lojas");

            migrationBuilder.DropTable(
                name: "Empresas");

            migrationBuilder.DropIndex(
                name: "IX_Lojas_EmpresaId",
                table: "Lojas");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "Lojas");
        }
    }
}
