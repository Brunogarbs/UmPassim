using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmPassim.Infra.Persistencia.Migrations;

/// <inheritdoc />
public partial class _20270102011850_Semana : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "check_ins",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                semana = table.Column<DateOnly>(type: "date", nullable: false),
                motivos = table.Column<string[]>(type: "text[]", nullable: false),
                proxima_semana = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_check_ins", x => x.id);
                table.ForeignKey(
                    name: "fk_check_ins_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "medicoes",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                data = table.Column<DateOnly>(type: "date", nullable: false),
                valor = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                indicador_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_medicoes", x => x.id);
                table.ForeignKey(
                    name: "fk_medicoes_indicadores_indicador_id",
                    column: x => x.indicador_id,
                    principalTable: "indicadores",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "registros",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                meta_id = table.Column<Guid>(type: "uuid", nullable: false),
                data = table.Column<DateOnly>(type: "date", nullable: false),
                quantidade = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_registros", x => x.id);
                table.ForeignKey(
                    name: "fk_registros_metas_meta_id",
                    column: x => x.meta_id,
                    principalTable: "metas",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_registros_usuarios_usuario_id",
                    column: x => x.usuario_id,
                    principalTable: "usuarios",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_check_ins_usuario_id_semana",
            table: "check_ins",
            columns: new[] { "usuario_id", "semana" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_medicoes_indicador_id_data",
            table: "medicoes",
            columns: new[] { "indicador_id", "data" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_registros_meta_id_data",
            table: "registros",
            columns: new[] { "meta_id", "data" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_registros_usuario_id_data",
            table: "registros",
            columns: new[] { "usuario_id", "data" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "check_ins");

        migrationBuilder.DropTable(
            name: "medicoes");

        migrationBuilder.DropTable(
            name: "registros");
    }
}
