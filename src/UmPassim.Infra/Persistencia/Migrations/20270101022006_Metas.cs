using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmPassim.Infra.Persistencia.Migrations;

/// <inheritdoc />
public partial class _20270101022006_Metas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ciclos",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                titulo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                inicio = table.Column<DateOnly>(type: "date", nullable: false),
                fim = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_ciclos", x => x.id);
                table.ForeignKey(
                    name: "fk_ciclos_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "metas",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                ciclo_id = table.Column<Guid>(type: "uuid", nullable: false),
                area = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                subcategoria = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                titulo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                porque = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                onde_quer_chegar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                esporte = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                objetivo_no_esporte = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                situacao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                incluida_em = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_metas", x => x.id);
                table.ForeignKey(
                    name: "fk_metas_ciclos_ciclo_id",
                    column: x => x.ciclo_id,
                    principalTable: "ciclos",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_metas_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "indicadores",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                medida = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                valor_inicial = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                valor_desejado = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                meta_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_indicadores", x => x.id);
                table.ForeignKey(
                    name: "fk_indicadores_metas_meta_id",
                    column: x => x.meta_id,
                    principalTable: "metas",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "planos",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                versao = table.Column<int>(type: "integer", nullable: false),
                vigente_desde = table.Column<DateOnly>(type: "date", nullable: false),
                prazo = table.Column<DateOnly>(type: "date", nullable: false),
                ritmo_normal = table.Column<int>(type: "integer", nullable: true),
                ritmo_minimo = table.Column<int>(type: "integer", nullable: true),
                valor_desejado = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                valor_inicial = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                parcela = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                percentual_apertado = table.Column<int>(type: "integer", nullable: true),
                juros_ao_mes = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                motivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                meta_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_planos", x => x.id);
                table.ForeignKey(
                    name: "fk_planos_metas_meta_id",
                    column: x => x.meta_id,
                    principalTable: "metas",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_ciclos_usuario_id_inicio",
            table: "ciclos",
            columns: new[] { "usuario_id", "inicio" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_indicadores_meta_id_medida",
            table: "indicadores",
            columns: new[] { "meta_id", "medida" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_metas_ciclo_id",
            table: "metas",
            column: "ciclo_id");

        migrationBuilder.CreateIndex(
            name: "ix_metas_usuario_id",
            table: "metas",
            column: "usuario_id");

        migrationBuilder.CreateIndex(
            name: "ix_planos_meta_id_versao",
            table: "planos",
            columns: new[] { "meta_id", "versao" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "indicadores");

        migrationBuilder.DropTable(
            name: "planos");

        migrationBuilder.DropTable(
            name: "metas");

        migrationBuilder.DropTable(
            name: "ciclos");
    }
}
