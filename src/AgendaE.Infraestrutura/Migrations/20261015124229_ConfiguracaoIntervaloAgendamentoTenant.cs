using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaE.Infraestrutura.Migrations
{
    /// <inheritdoc />
    public partial class ConfiguracaoIntervaloAgendamentoTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IntervaloAgendamentoMinutos",
                table: "Tenants",
                type: "int",
                nullable: false,
                defaultValue: 15);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IntervaloAgendamentoMinutos",
                table: "Tenants");
        }
    }
}
