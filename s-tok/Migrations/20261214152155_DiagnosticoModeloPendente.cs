using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace s_tok.Migrations
{
    /// <inheritdoc />
    public partial class DiagnosticoModeloPendente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lojas_Empresas_EmpresaId",
                table: "Lojas");

            migrationBuilder.AddForeignKey(
                name: "FK_Lojas_Empresas_EmpresaId",
                table: "Lojas",
                column: "EmpresaId",
                principalTable: "Empresas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lojas_Empresas_EmpresaId",
                table: "Lojas");

            migrationBuilder.AddForeignKey(
                name: "FK_Lojas_Empresas_EmpresaId",
                table: "Lojas",
                column: "EmpresaId",
                principalTable: "Empresas",
                principalColumn: "Id");
        }
    }
}
