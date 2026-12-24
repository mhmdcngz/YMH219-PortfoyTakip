using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PortfoyTakip.Veri.Migrations
{
    // İlk üç tabloyu oluşturur: Portfoyler, Varliklar ve Islemler. EF Core tarafından üretildi.
    public partial class IlkTablolar : Migration
    {
        // Tabloları oluşturur.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Portföyler tablosu.
            migrationBuilder.CreateTable(
                name: "Portfoyler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Portfoyler", x => x.Id);
                });

            // Varlıklar tablosu, bütün varlık türleri bir arada.
            migrationBuilder.CreateTable(
                name: "Varliklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Sembol = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SonFiyat = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: true),
                    FiyatTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VarlikTuru = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AltinBirimi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SatisKuru = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Varliklar", x => x.Id);
                });

            // İşlemler tablosu, diğer iki tabloya bağlıdır.
            migrationBuilder.CreateTable(
                name: "Islemler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PortfoyId = table.Column<int>(type: "int", nullable: false),
                    VarlikId = table.Column<int>(type: "int", nullable: false),
                    Tur = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Miktar = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Islemler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Islemler_Portfoyler_PortfoyId",
                        column: x => x.PortfoyId,
                        principalTable: "Portfoyler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Islemler_Varliklar_VarlikId",
                        column: x => x.VarlikId,
                        principalTable: "Varliklar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Portföye ve varlığa göre aramayı hızlandırır.
            migrationBuilder.CreateIndex(
                name: "IX_Islemler_PortfoyId",
                table: "Islemler",
                column: "PortfoyId");

            migrationBuilder.CreateIndex(
                name: "IX_Islemler_VarlikId",
                table: "Islemler",
                column: "VarlikId");

            // Aynı portföy adının ve aynı sembolün tekrar kaydedilmesini engeller.
            migrationBuilder.CreateIndex(
                name: "IX_Portfoyler_Ad",
                table: "Portfoyler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Varliklar_VarlikTuru_Sembol",
                table: "Varliklar",
                columns: new[] { "VarlikTuru", "Sembol" },
                unique: true);
        }

        // Yapılanı geri alır, tabloları siler.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Diğer tablolara bağlı olduğu için önce işlemler silinir.
            migrationBuilder.DropTable(
                name: "Islemler");

            migrationBuilder.DropTable(
                name: "Portfoyler");

            migrationBuilder.DropTable(
                name: "Varliklar");
        }
    }
}
