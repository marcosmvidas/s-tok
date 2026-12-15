using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace s_tok.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarAuditoriaCaixa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_EquipeId",
                table: "CaixaSessoes");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_LojaId",
                table: "CaixaSessoes");

            migrationBuilder.AddColumn<string>(
                name: "AbertoPorIdentityUserId",
                table: "CaixaSessoes",
                type: "TEXT",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "DiferencaFechamento",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FechadoPorIdentityUserId",
                table: "CaixaSessoes",
                type: "TEXT",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoFechamento",
                table: "CaixaSessoes",
                type: "TEXT",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SaldoEsperadoFechamento",
                table: "CaixaSessoes",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_AbertoPorIdentityUserId",
                table: "CaixaSessoes",
                column: "AbertoPorIdentityUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_EquipeId",
                table: "CaixaSessoes",
                column: "EquipeId",
                unique: true,
                filter: "\"FechadoEm\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_FechadoPorIdentityUserId",
                table: "CaixaSessoes",
                column: "FechadoPorIdentityUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_LojaId_AbertoEm",
                table: "CaixaSessoes",
                columns: new[] { "LojaId", "AbertoEm" });

            migrationBuilder.AddForeignKey(
                name: "FK_CaixaSessoes_AspNetUsers_AbertoPorIdentityUserId",
                table: "CaixaSessoes",
                column: "AbertoPorIdentityUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CaixaSessoes_AspNetUsers_FechadoPorIdentityUserId",
                table: "CaixaSessoes",
                column: "FechadoPorIdentityUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CaixaSessoes_AspNetUsers_AbertoPorIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropForeignKey(
                name: "FK_CaixaSessoes_AspNetUsers_FechadoPorIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_AbertoPorIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_EquipeId",
                table: "CaixaSessoes");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_FechadoPorIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropIndex(
                name: "IX_CaixaSessoes_LojaId_AbertoEm",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "AbertoPorIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "DiferencaFechamento",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "FechadoPorIdentityUserId",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "MotivoFechamento",
                table: "CaixaSessoes");

            migrationBuilder.DropColumn(
                name: "SaldoEsperadoFechamento",
                table: "CaixaSessoes");

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_EquipeId",
                table: "CaixaSessoes",
                column: "EquipeId");

            migrationBuilder.CreateIndex(
                name: "IX_CaixaSessoes_LojaId",
                table: "CaixaSessoes",
                column: "LojaId");
        }
    }
}
