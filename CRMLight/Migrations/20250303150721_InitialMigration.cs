using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRMLight.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BalancoAnuais",
                columns: table => new
                {
                    Ano = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TotalEntradas = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalDespesas = table.Column<int>(type: "INTEGER", nullable: false),
                    SaldoTotal = table.Column<int>(type: "INTEGER", nullable: false, computedColumnSql: "[TotalEntradas] - [TotalDespesas]", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalancoAnuais", x => x.Ano);
                });

            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NomeCompleto = table.Column<string>(type: "TEXT", nullable: false),
                    CartaoCidadao = table.Column<string>(type: "TEXT", nullable: true),
                    NIF = table.Column<string>(type: "TEXT", nullable: true),
                    DataNascimento = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Morada = table.Column<string>(type: "TEXT", nullable: true),
                    Telemovel = table.Column<string>(type: "TEXT", nullable: true),
                    Email = table.Column<string>(type: "TEXT", nullable: true),
                    IBAN = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "Eventos",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TipoEvento = table.Column<string>(type: "TEXT", nullable: false),
                    DataEvento = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PrecoSocio = table.Column<int>(type: "INTEGER", nullable: false),
                    PrecoCliente = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Eventos", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "Socios",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NomeCompleto = table.Column<string>(type: "TEXT", nullable: false),
                    CartaoCidadao = table.Column<string>(type: "TEXT", nullable: true),
                    NIF = table.Column<string>(type: "TEXT", nullable: true),
                    DataNascimento = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Morada = table.Column<string>(type: "TEXT", nullable: true),
                    Telemovel = table.Column<string>(type: "TEXT", nullable: true),
                    Email = table.Column<string>(type: "TEXT", nullable: true),
                    IBAN = table.Column<string>(type: "TEXT", nullable: true),
                    DataAdesao = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DataVencimentoQuotas = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TipoQuota = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 1),
                    ValorQuotas = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Socios", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "BalancoEventos",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EventoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Entradas = table.Column<int>(type: "INTEGER", nullable: false),
                    Despesas = table.Column<int>(type: "INTEGER", nullable: false),
                    SaldoTotal = table.Column<int>(type: "INTEGER", nullable: false, computedColumnSql: "[Entradas] - [Despesas]", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalancoEventos", x => x.ID);
                    table.ForeignKey(
                        name: "FK_BalancoEventos_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EventoClientes",
                columns: table => new
                {
                    EventoId = table.Column<int>(type: "INTEGER", nullable: false),
                    ClienteId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventoClientes", x => new { x.EventoId, x.ClienteId });
                    table.ForeignKey(
                        name: "FK_EventoClientes_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EventoClientes_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EventoSocios",
                columns: table => new
                {
                    EventoId = table.Column<int>(type: "INTEGER", nullable: false),
                    SocioId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventoSocios", x => new { x.EventoId, x.SocioId });
                    table.ForeignKey(
                        name: "FK_EventoSocios_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EventoSocios_Socios_SocioId",
                        column: x => x.SocioId,
                        principalTable: "Socios",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BalancoEventos_EventoId",
                table: "BalancoEventos",
                column: "EventoId");

            migrationBuilder.CreateIndex(
                name: "idx_cliente_email",
                table: "Clientes",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_EventoClientes_ClienteId",
                table: "EventoClientes",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "idx_evento_data",
                table: "Eventos",
                column: "DataEvento");

            migrationBuilder.CreateIndex(
                name: "IX_EventoSocios_SocioId",
                table: "EventoSocios",
                column: "SocioId");

            migrationBuilder.CreateIndex(
                name: "idx_socio_email",
                table: "Socios",
                column: "Email");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BalancoAnuais");

            migrationBuilder.DropTable(
                name: "BalancoEventos");

            migrationBuilder.DropTable(
                name: "EventoClientes");

            migrationBuilder.DropTable(
                name: "EventoSocios");

            migrationBuilder.DropTable(
                name: "Clientes");

            migrationBuilder.DropTable(
                name: "Eventos");

            migrationBuilder.DropTable(
                name: "Socios");
        }
    }
}
