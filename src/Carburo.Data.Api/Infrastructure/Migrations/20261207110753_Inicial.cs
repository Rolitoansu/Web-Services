using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Carburo.Data.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Combustibles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Unidad = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Combustibles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Municipios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Municipios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Estaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExtCode = table.Column<int>(type: "int", nullable: false),
                    Rotulo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Horario = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Localidad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CodigoPostal = table.Column<string>(type: "nchar(5)", fixedLength: true, maxLength: 5, nullable: false),
                    MunicipioId = table.Column<int>(type: "int", nullable: false),
                    Ubicacion = table.Column<Point>(type: "geography", nullable: false),
                    Margen = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Remision = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TipoVenta = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    PorcentajeBioetanol = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    PorcentajeEsterMetilico = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    UltimaActualizacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Estaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Estaciones_Municipios_MunicipioId",
                        column: x => x.MunicipioId,
                        principalTable: "Municipios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CombustiblesDisponibles",
                columns: table => new
                {
                    EstacionId = table.Column<int>(type: "int", nullable: false),
                    CombustibleId = table.Column<int>(type: "int", nullable: false),
                    PrecioActual = table.Column<decimal>(type: "decimal(6,3)", precision: 6, scale: 3, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombustiblesDisponibles", x => new { x.EstacionId, x.CombustibleId });
                    table.ForeignKey(
                        name: "FK_CombustiblesDisponibles_Combustibles_CombustibleId",
                        column: x => x.CombustibleId,
                        principalTable: "Combustibles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CombustiblesDisponibles_Estaciones_EstacionId",
                        column: x => x.EstacionId,
                        principalTable: "Estaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Favoritas",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EstacionId = table.Column<int>(type: "int", nullable: false),
                    CreadaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Favoritas", x => new { x.UserId, x.EstacionId });
                    table.ForeignKey(
                        name: "FK_Favoritas_Estaciones_EstacionId",
                        column: x => x.EstacionId,
                        principalTable: "Estaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PreciosCombustible",
                columns: table => new
                {
                    EstacionId = table.Column<int>(type: "int", nullable: false),
                    CombustibleId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(6,3)", precision: 6, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreciosCombustible", x => new { x.EstacionId, x.CombustibleId, x.Fecha });
                    table.ForeignKey(
                        name: "FK_PreciosCombustible_Combustibles_CombustibleId",
                        column: x => x.CombustibleId,
                        principalTable: "Combustibles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreciosCombustible_Estaciones_EstacionId",
                        column: x => x.EstacionId,
                        principalTable: "Estaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Combustibles",
                columns: new[] { "Id", "Codigo", "Nombre", "Unidad" },
                values: new object[,]
                {
                    { 1, "G95E5", "Gasolina 95 E5", "€/l" },
                    { 2, "G95E10", "Gasolina 95 E10", "€/l" },
                    { 3, "G95E5P", "Gasolina 95 E5 Premium", "€/l" },
                    { 4, "G95E25", "Gasolina 95 E25", "€/l" },
                    { 5, "G95E85", "Gasolina 95 E85", "€/l" },
                    { 6, "G98E5", "Gasolina 98 E5", "€/l" },
                    { 7, "G98E10", "Gasolina 98 E10", "€/l" },
                    { 8, "GREN", "Gasolina renovable", "€/l" },
                    { 9, "GOA", "Gasóleo A", "€/l" },
                    { 10, "GOAP", "Gasóleo Premium", "€/l" },
                    { 11, "GOB", "Gasóleo B", "€/l" },
                    { 12, "DREN", "Diésel renovable", "€/l" },
                    { 13, "BIOD", "Biodiésel", "€/l" },
                    { 14, "BIOE", "Bioetanol", "€/l" },
                    { 15, "GLP", "Gases licuados del petróleo", "€/l" },
                    { 16, "GNC", "Gas natural comprimido", "€/kg" },
                    { 17, "GNL", "Gas natural licuado", "€/kg" },
                    { 18, "BGNC", "Biogás natural comprimido", "€/kg" },
                    { 19, "BGNL", "Biogás natural licuado", "€/kg" },
                    { 20, "H2", "Hidrógeno", "€/kg" },
                    { 21, "ADBLUE", "AdBlue", "€/l" },
                    { 22, "NH3", "Amoniaco", "€/kg" },
                    { 23, "MET", "Metanol", "€/l" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Combustibles_Codigo",
                table: "Combustibles",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CombustiblesDisponibles_CombustibleId_PrecioActual",
                table: "CombustiblesDisponibles",
                columns: new[] { "CombustibleId", "PrecioActual" });

            migrationBuilder.CreateIndex(
                name: "IX_Estaciones_ExtCode",
                table: "Estaciones",
                column: "ExtCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Estaciones_MunicipioId",
                table: "Estaciones",
                column: "MunicipioId");

            migrationBuilder.CreateIndex(
                name: "IX_Estaciones_Rotulo",
                table: "Estaciones",
                column: "Rotulo");

            migrationBuilder.CreateIndex(
                name: "IX_Favoritas_EstacionId",
                table: "Favoritas",
                column: "EstacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Municipios_Nombre",
                table: "Municipios",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_PreciosCombustible_CombustibleId_Fecha",
                table: "PreciosCombustible",
                columns: new[] { "CombustibleId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_PreciosCombustible_Fecha",
                table: "PreciosCombustible",
                column: "Fecha");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CombustiblesDisponibles");

            migrationBuilder.DropTable(
                name: "Favoritas");

            migrationBuilder.DropTable(
                name: "PreciosCombustible");

            migrationBuilder.DropTable(
                name: "Combustibles");

            migrationBuilder.DropTable(
                name: "Estaciones");

            migrationBuilder.DropTable(
                name: "Municipios");
        }
    }
}
