using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PortfoyTakip.Veri.Migrations
{
    // Türlere göre hedef payların tutulduğu tabloyu ekler. EF Core tarafından üretildi.
    public partial class HedefDagilim : Migration
    {
        // Tabloyu, yüzde kuralını ve portföyle ilişkisini oluşturur.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HedefDagilimlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PortfoyId = table.Column<int>(type: "int", nullable: false),
                    VarlikTuru = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Yuzde = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HedefDagilimlar", x => x.Id);
                    table.CheckConstraint("CK_HedefDagilimlar_Yuzde", "[Yuzde] > 0 AND [Yuzde] <= 100");
                    table.ForeignKey(
                        name: "FK_HedefDagilimlar_Portfoyler_PortfoyId",
                        column: x => x.PortfoyId,
                        principalTable: "Portfoyler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Bir portföyde aynı türe iki hedef konmasını engeller.
            migrationBuilder.CreateIndex(
                name: "IX_HedefDagilimlar_PortfoyId_VarlikTuru",
                table: "HedefDagilimlar",
                columns: new[] { "PortfoyId", "VarlikTuru" },
                unique: true);
        }

        // Yapılanı geri alır, tabloyu siler.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HedefDagilimlar");
        }
    }
}
