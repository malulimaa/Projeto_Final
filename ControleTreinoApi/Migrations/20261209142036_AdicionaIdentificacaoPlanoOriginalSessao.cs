using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControleTreinoApi.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaIdentificacaoPlanoOriginalSessao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdentificacaoPlanoOriginal",
                table: "Sessoes",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdentificacaoPlanoOriginal",
                table: "Sessoes");
        }
    }
}
