using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControleTreinoApi.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaIndiceUnicoRegistroSerie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RegistrosSerieExecutadas_SessaoId",
                table: "RegistrosSerieExecutadas");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosSerieExecutadas_SessaoId_NumeroSerie",
                table: "RegistrosSerieExecutadas",
                columns: new[] { "SessaoId", "NumeroSerie" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RegistrosSerieExecutadas_SessaoId_NumeroSerie",
                table: "RegistrosSerieExecutadas");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosSerieExecutadas_SessaoId",
                table: "RegistrosSerieExecutadas",
                column: "SessaoId");
        }
    }
}
