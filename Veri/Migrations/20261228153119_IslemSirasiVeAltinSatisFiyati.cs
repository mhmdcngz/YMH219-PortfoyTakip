using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PortfoyTakip.Veri.Migrations
{
    // İşlemlere gün içi sırayı, altına satış fiyatını ekler. EF Core tarafından üretildi.
    public partial class IslemSirasiVeAltinSatisFiyati : Migration
    {
        // İki sütunu ekler. Eski altınların satış fiyatı boş kalır, ilk güncellemede dolar.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SatisFiyati",
                table: "Varliklar",
                type: "decimal(28,8)",
                precision: 28,
                scale: 8,
                nullable: true);

            // Eski işlemlerin sırası bilinmediği için 0 olur, hesapları eskisi gibi kalır.
            migrationBuilder.AddColumn<int>(
                name: "Sira",
                table: "Islemler",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        // Yapılanı geri alır, sütunları siler.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SatisFiyati",
                table: "Varliklar");

            migrationBuilder.DropColumn(
                name: "Sira",
                table: "Islemler");
        }
    }
}
