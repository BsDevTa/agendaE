using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaE.Infraestrutura.Migrations
{
    /// <inheritdoc />
    public partial class PersistenciaRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    SessaoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    TokenHash = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    ExpiraEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    ConsumidoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    RevogadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_UsuariosTenants_TenantId_UsuarioId",
                        columns: x => new { x.TenantId, x.UsuarioId },
                        principalTable: "UsuariosTenants",
                        principalColumns: new[] { "TenantId", "UsuarioId" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_SessaoId_ConsumidoEm_RevogadoEm",
                table: "RefreshTokens",
                columns: new[] { "SessaoId", "ConsumidoEm", "RevogadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TenantId_UsuarioId",
                table: "RefreshTokens",
                columns: new[] { "TenantId", "UsuarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RefreshTokens");

        }
    }
}
