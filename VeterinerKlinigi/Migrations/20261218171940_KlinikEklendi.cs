using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Migrations
{
    /// <inheritdoc />
    public partial class KlinikEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Hizmetler_Ad",
                table: "Hizmetler");

            migrationBuilder.DropIndex(
                name: "IX_CalismaSaatleri_Gun",
                table: "CalismaSaatleri");

            migrationBuilder.AddColumn<int>(
                name: "KlinikId",
                table: "Veterinerler",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "KlinikId",
                table: "Hizmetler",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "KlinikId",
                table: "CalismaSaatleri",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "Klinikler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Adres = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Eposta = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Aktif = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Klinikler", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Klinikler",
                columns: new[] { "Id", "Aciklama", "Ad", "Adres", "Aktif", "Eposta", "Telefon" },
                values: new object[] { 1, "Muayene, aşı, cerrahi ve bakım hizmetleri.", "Merkez Veteriner Kliniği", "Esentepe Kampüsü, Serdivan / Sakarya", true, "merkez@veterinerklinigi.example", "0264 000 00 00" });

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KlinikId",
                table: "Veterinerler",
                column: "KlinikId");

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_KlinikId_Ad",
                table: "Hizmetler",
                columns: new[] { "KlinikId", "Ad" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CalismaSaatleri_KlinikId_Gun",
                table: "CalismaSaatleri",
                columns: new[] { "KlinikId", "Gun" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CalismaSaatleri_Klinikler_KlinikId",
                table: "CalismaSaatleri",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Hizmetler_Klinikler_KlinikId",
                table: "Hizmetler",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Veterinerler_Klinikler_KlinikId",
                table: "Veterinerler",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CalismaSaatleri_Klinikler_KlinikId",
                table: "CalismaSaatleri");

            migrationBuilder.DropForeignKey(
                name: "FK_Hizmetler_Klinikler_KlinikId",
                table: "Hizmetler");

            migrationBuilder.DropForeignKey(
                name: "FK_Veterinerler_Klinikler_KlinikId",
                table: "Veterinerler");

            migrationBuilder.DropTable(
                name: "Klinikler");

            migrationBuilder.DropIndex(
                name: "IX_Veterinerler_KlinikId",
                table: "Veterinerler");

            migrationBuilder.DropIndex(
                name: "IX_Hizmetler_KlinikId_Ad",
                table: "Hizmetler");

            migrationBuilder.DropIndex(
                name: "IX_CalismaSaatleri_KlinikId_Gun",
                table: "CalismaSaatleri");

            migrationBuilder.DropColumn(
                name: "KlinikId",
                table: "Veterinerler");

            migrationBuilder.DropColumn(
                name: "KlinikId",
                table: "Hizmetler");

            migrationBuilder.DropColumn(
                name: "KlinikId",
                table: "CalismaSaatleri");

            migrationBuilder.CreateIndex(
                name: "IX_Hizmetler_Ad",
                table: "Hizmetler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CalismaSaatleri_Gun",
                table: "CalismaSaatleri",
                column: "Gun",
                unique: true);
        }
    }
}
