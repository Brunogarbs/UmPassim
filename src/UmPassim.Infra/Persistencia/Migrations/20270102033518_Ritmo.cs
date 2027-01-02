using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmPassim.Infra.Persistencia.Migrations;

/// <inheritdoc />
public partial class _20270102033518_Ritmo : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "encerrado_em",
            table: "planos",
            type: "date",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "encerrado_em",
            table: "planos");
    }
}
