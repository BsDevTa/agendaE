using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaE.Infraestrutura.Migrations
{
    /// <inheritdoc />
    public partial class ConvitesCliente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "UsuarioId",
                table: "Clientes",
                type: "char(36)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConvitesClientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ClienteId = table.Column<Guid>(type: "char(36)", nullable: false),
                    CriadoPorUsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmailConvidado = table.Column<string>(type: "varchar(320)", maxLength: 320, nullable: false),
                    TokenHash = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    ExpiraEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    UsadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    RevogadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConvitesClientes", x => x.Id);
                    table.UniqueConstraint("AK_ConvitesClientes_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_ConvitesClientes_Clientes_TenantId_ClienteId",
                        columns: x => new { x.TenantId, x.ClienteId },
                        principalTable: "Clientes",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConvitesClientes_UsuariosTenants_TenantId_CriadoPorUsuarioId",
                        columns: x => new { x.TenantId, x.CriadoPorUsuarioId },
                        principalTable: "UsuariosTenants",
                        principalColumns: new[] { "TenantId", "UsuarioId" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_TenantId_UsuarioId",
                table: "Clientes",
                columns: new[] { "TenantId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConvitesClientes_TenantId_ClienteId_RevogadoEm_UsadoEm",
                table: "ConvitesClientes",
                columns: new[] { "TenantId", "ClienteId", "RevogadoEm", "UsadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_ConvitesClientes_TenantId_CriadoPorUsuarioId",
                table: "ConvitesClientes",
                columns: new[] { "TenantId", "CriadoPorUsuarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_ConvitesClientes_TokenHash",
                table: "ConvitesClientes",
                column: "TokenHash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Clientes_UsuariosTenants_TenantId_UsuarioId",
                table: "Clientes",
                columns: new[] { "TenantId", "UsuarioId" },
                principalTable: "UsuariosTenants",
                principalColumns: new[] { "TenantId", "UsuarioId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clientes_UsuariosTenants_TenantId_UsuarioId",
                table: "Clientes");

            migrationBuilder.DropTable(
                name: "ConvitesClientes");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_TenantId_UsuarioId",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "UsuarioId",
                table: "Clientes");
        }
    }
}
