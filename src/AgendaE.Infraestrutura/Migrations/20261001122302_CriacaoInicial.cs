using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgendaE.Infraestrutura.Migrations
{
    /// <inheritdoc />
    public partial class CriacaoInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    Nome = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    RazaoSocial = table.Column<string>(type: "longtext", nullable: true),
                    Documento = table.Column<string>(type: "longtext", nullable: true),
                    Email = table.Column<string>(type: "longtext", nullable: true),
                    Telefone = table.Column<string>(type: "longtext", nullable: true),
                    Slug = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    TipoNegocio = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    FusoHorario = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    Email = table.Column<string>(type: "varchar(320)", maxLength: 320, nullable: false),
                    Nome = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    SenhaHash = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Nome = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    Email = table.Column<string>(type: "varchar(320)", maxLength: 320, nullable: true),
                    Telefone = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    Documento = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id);
                    table.UniqueConstraint("AK_Clientes_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Clientes_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Estabelecimentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    NomeFantasia = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    Slug = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Descricao = table.Column<string>(type: "longtext", nullable: true),
                    Telefone = table.Column<string>(type: "longtext", nullable: true),
                    WhatsApp = table.Column<string>(type: "longtext", nullable: true),
                    Email = table.Column<string>(type: "longtext", nullable: true),
                    Endereco = table.Column<string>(type: "longtext", nullable: true),
                    Numero = table.Column<string>(type: "longtext", nullable: true),
                    Complemento = table.Column<string>(type: "longtext", nullable: true),
                    Bairro = table.Column<string>(type: "longtext", nullable: true),
                    Cidade = table.Column<string>(type: "longtext", nullable: true),
                    Estado = table.Column<string>(type: "longtext", nullable: true),
                    Cep = table.Column<string>(type: "longtext", nullable: true),
                    LogoUrl = table.Column<string>(type: "longtext", nullable: true),
                    CorPrincipal = table.Column<string>(type: "longtext", nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Estabelecimentos", x => x.Id);
                    table.UniqueConstraint("AK_Estabelecimentos_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Estabelecimentos_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ModulosTenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Modulo = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    AtivadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    DesativadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModulosTenants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModulosTenants_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Servicos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Nome = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    Descricao = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    DuracaoMinutos = table.Column<int>(type: "int", nullable: false),
                    Preco = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Servicos", x => x.Id);
                    table.UniqueConstraint("AK_Servicos_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Servicos_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UsuariosTenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Perfil = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    UnidadeId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuariosTenants", x => x.Id);
                    table.UniqueConstraint("AK_UsuariosTenants_TenantId_UsuarioId", x => new { x.TenantId, x.UsuarioId });
                    table.ForeignKey(
                        name: "FK_UsuariosTenants_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuariosTenants_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ModulosEstabelecimentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EstabelecimentoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Modulo = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    AtivadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    DesativadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModulosEstabelecimentos", x => x.Id);
                    table.UniqueConstraint("AK_ModulosEstabelecimentos_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_ModulosEstabelecimentos_Estabelecimentos_TenantId_Estabeleci~",
                        columns: x => new { x.TenantId, x.EstabelecimentoId },
                        principalTable: "Estabelecimentos",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Unidades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EstabelecimentoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Nome = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    FusoHorario = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Unidades", x => x.Id);
                    table.UniqueConstraint("AK_Unidades_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Unidades_Estabelecimentos_TenantId_EstabelecimentoId",
                        columns: x => new { x.TenantId, x.EstabelecimentoId },
                        principalTable: "Estabelecimentos",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Profissionais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Nome = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Profissionais", x => x.Id);
                    table.UniqueConstraint("AK_Profissionais_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Profissionais_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Profissionais_UsuariosTenants_TenantId_UsuarioId",
                        columns: x => new { x.TenantId, x.UsuarioId },
                        principalTable: "UsuariosTenants",
                        principalColumns: new[] { "TenantId", "UsuarioId" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ExcecoesHorarioUnidade",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Inicio = table.Column<TimeOnly>(type: "time", nullable: true),
                    Fim = table.Column<TimeOnly>(type: "time", nullable: true),
                    Fechada = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Descricao = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExcecoesHorarioUnidade", x => x.Id);
                    table.UniqueConstraint("AK_ExcecoesHorarioUnidade_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_ExcecoesHorarioUnidade_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExcecoesHorarioUnidade_Unidades_TenantId_UnidadeId",
                        columns: x => new { x.TenantId, x.UnidadeId },
                        principalTable: "Unidades",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "HorariosFuncionamentoUnidade",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "char(36)", nullable: false),
                    DiaSemana = table.Column<int>(type: "int", nullable: false),
                    Inicio = table.Column<TimeOnly>(type: "time", nullable: false),
                    Fim = table.Column<TimeOnly>(type: "time", nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HorariosFuncionamentoUnidade", x => x.Id);
                    table.UniqueConstraint("AK_HorariosFuncionamentoUnidade_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_HorariosFuncionamentoUnidade_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HorariosFuncionamentoUnidade_Unidades_TenantId_UnidadeId",
                        columns: x => new { x.TenantId, x.UnidadeId },
                        principalTable: "Unidades",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Agendamentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ProfissionalId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ClienteId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ServicoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Inicio = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    Fim = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Agendamentos", x => x.Id);
                    table.UniqueConstraint("AK_Agendamentos_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_Agendamentos_Clientes_TenantId_ClienteId",
                        columns: x => new { x.TenantId, x.ClienteId },
                        principalTable: "Clientes",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Agendamentos_Profissionais_TenantId_ProfissionalId",
                        columns: x => new { x.TenantId, x.ProfissionalId },
                        principalTable: "Profissionais",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Agendamentos_Servicos_TenantId_ServicoId",
                        columns: x => new { x.TenantId, x.ServicoId },
                        principalTable: "Servicos",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Agendamentos_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Agendamentos_Unidades_TenantId_UnidadeId",
                        columns: x => new { x.TenantId, x.UnidadeId },
                        principalTable: "Unidades",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "BloqueiosAgenda",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ProfissionalId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Inicio = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    Fim = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    Descricao = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BloqueiosAgenda", x => x.Id);
                    table.UniqueConstraint("AK_BloqueiosAgenda_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_BloqueiosAgenda_Profissionais_TenantId_ProfissionalId",
                        columns: x => new { x.TenantId, x.ProfissionalId },
                        principalTable: "Profissionais",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BloqueiosAgenda_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BloqueiosAgenda_Unidades_TenantId_UnidadeId",
                        columns: x => new { x.TenantId, x.UnidadeId },
                        principalTable: "Unidades",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "IndisponibilidadesProfissionais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ProfissionalId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Inicio = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    Fim = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    Tipo = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false),
                    Descricao = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IndisponibilidadesProfissionais", x => x.Id);
                    table.UniqueConstraint("AK_IndisponibilidadesProfissionais_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_IndisponibilidadesProfissionais_Profissionais_TenantId_Profi~",
                        columns: x => new { x.TenantId, x.ProfissionalId },
                        principalTable: "Profissionais",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IndisponibilidadesProfissionais_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ProfissionaisUnidades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ProfissionalId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfissionaisUnidades", x => x.Id);
                    table.UniqueConstraint("AK_ProfissionaisUnidades_TenantId_ProfissionalId_UnidadeId", x => new { x.TenantId, x.ProfissionalId, x.UnidadeId });
                    table.ForeignKey(
                        name: "FK_ProfissionaisUnidades_Profissionais_TenantId_ProfissionalId",
                        columns: x => new { x.TenantId, x.ProfissionalId },
                        principalTable: "Profissionais",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProfissionaisUnidades_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProfissionaisUnidades_Unidades_TenantId_UnidadeId",
                        columns: x => new { x.TenantId, x.UnidadeId },
                        principalTable: "Unidades",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "DisponibilidadesProfissionais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    TenantId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ProfissionalId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "char(36)", nullable: false),
                    DiaSemana = table.Column<int>(type: "int", nullable: false),
                    Inicio = table.Column<TimeOnly>(type: "time", nullable: false),
                    Fim = table.Column<TimeOnly>(type: "time", nullable: false),
                    Ativo = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DisponibilidadesProfissionais", x => x.Id);
                    table.UniqueConstraint("AK_DisponibilidadesProfissionais_TenantId_Id", x => new { x.TenantId, x.Id });
                    table.ForeignKey(
                        name: "FK_DisponibilidadesProfissionais_ProfissionaisUnidades_TenantId~",
                        columns: x => new { x.TenantId, x.ProfissionalId, x.UnidadeId },
                        principalTable: "ProfissionaisUnidades",
                        principalColumns: new[] { "TenantId", "ProfissionalId", "UnidadeId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DisponibilidadesProfissionais_Profissionais_TenantId_Profiss~",
                        columns: x => new { x.TenantId, x.ProfissionalId },
                        principalTable: "Profissionais",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DisponibilidadesProfissionais_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DisponibilidadesProfissionais_Unidades_TenantId_UnidadeId",
                        columns: x => new { x.TenantId, x.UnidadeId },
                        principalTable: "Unidades",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Agendamentos_TenantId_ClienteId",
                table: "Agendamentos",
                columns: new[] { "TenantId", "ClienteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Agendamentos_TenantId_ProfissionalId",
                table: "Agendamentos",
                columns: new[] { "TenantId", "ProfissionalId" });

            migrationBuilder.CreateIndex(
                name: "IX_Agendamentos_TenantId_ServicoId",
                table: "Agendamentos",
                columns: new[] { "TenantId", "ServicoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Agendamentos_TenantId_UnidadeId_ProfissionalId_Inicio_Fim",
                table: "Agendamentos",
                columns: new[] { "TenantId", "UnidadeId", "ProfissionalId", "Inicio", "Fim" });

            migrationBuilder.CreateIndex(
                name: "IX_BloqueiosAgenda_TenantId_ProfissionalId",
                table: "BloqueiosAgenda",
                columns: new[] { "TenantId", "ProfissionalId" });

            migrationBuilder.CreateIndex(
                name: "IX_BloqueiosAgenda_TenantId_UnidadeId_Inicio_Fim_Ativo",
                table: "BloqueiosAgenda",
                columns: new[] { "TenantId", "UnidadeId", "Inicio", "Fim", "Ativo" });

            migrationBuilder.CreateIndex(
                name: "IX_DisponibilidadesProfissionais_TenantId_ProfissionalId_Unidad~",
                table: "DisponibilidadesProfissionais",
                columns: new[] { "TenantId", "ProfissionalId", "UnidadeId", "DiaSemana", "Ativo" });

            migrationBuilder.CreateIndex(
                name: "IX_DisponibilidadesProfissionais_TenantId_UnidadeId",
                table: "DisponibilidadesProfissionais",
                columns: new[] { "TenantId", "UnidadeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Estabelecimentos_TenantId_Slug",
                table: "Estabelecimentos",
                columns: new[] { "TenantId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExcecoesHorarioUnidade_TenantId_UnidadeId_Data_Ativo",
                table: "ExcecoesHorarioUnidade",
                columns: new[] { "TenantId", "UnidadeId", "Data", "Ativo" });

            migrationBuilder.CreateIndex(
                name: "IX_HorariosFuncionamentoUnidade_TenantId_UnidadeId_DiaSemana_At~",
                table: "HorariosFuncionamentoUnidade",
                columns: new[] { "TenantId", "UnidadeId", "DiaSemana", "Ativo" });

            migrationBuilder.CreateIndex(
                name: "IX_IndisponibilidadesProfissionais_TenantId_ProfissionalId_Inic~",
                table: "IndisponibilidadesProfissionais",
                columns: new[] { "TenantId", "ProfissionalId", "Inicio", "Fim", "Ativo" });

            migrationBuilder.CreateIndex(
                name: "IX_ModulosEstabelecimentos_TenantId_EstabelecimentoId_Modulo",
                table: "ModulosEstabelecimentos",
                columns: new[] { "TenantId", "EstabelecimentoId", "Modulo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ModulosTenants_TenantId_Modulo",
                table: "ModulosTenants",
                columns: new[] { "TenantId", "Modulo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Profissionais_TenantId_UsuarioId",
                table: "Profissionais",
                columns: new[] { "TenantId", "UsuarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProfissionaisUnidades_TenantId_UnidadeId",
                table: "ProfissionaisUnidades",
                columns: new[] { "TenantId", "UnidadeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Slug",
                table: "Tenants",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Unidades_TenantId_EstabelecimentoId_Nome",
                table: "Unidades",
                columns: new[] { "TenantId", "EstabelecimentoId", "Nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosTenants_UsuarioId",
                table: "UsuariosTenants",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Agendamentos");

            migrationBuilder.DropTable(
                name: "BloqueiosAgenda");

            migrationBuilder.DropTable(
                name: "DisponibilidadesProfissionais");

            migrationBuilder.DropTable(
                name: "ExcecoesHorarioUnidade");

            migrationBuilder.DropTable(
                name: "HorariosFuncionamentoUnidade");

            migrationBuilder.DropTable(
                name: "IndisponibilidadesProfissionais");

            migrationBuilder.DropTable(
                name: "ModulosEstabelecimentos");

            migrationBuilder.DropTable(
                name: "ModulosTenants");

            migrationBuilder.DropTable(
                name: "Clientes");

            migrationBuilder.DropTable(
                name: "Servicos");

            migrationBuilder.DropTable(
                name: "ProfissionaisUnidades");

            migrationBuilder.DropTable(
                name: "Profissionais");

            migrationBuilder.DropTable(
                name: "Unidades");

            migrationBuilder.DropTable(
                name: "UsuariosTenants");

            migrationBuilder.DropTable(
                name: "Estabelecimentos");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "Tenants");
        }
    }
}
