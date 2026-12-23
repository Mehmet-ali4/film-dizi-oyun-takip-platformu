using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FilmDiziOyunTakip.Data.Migrations
{
    /// <inheritdoc />
    public partial class FilmIzlenenDakikaEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IzlenenDakika",
                table: "Icerik",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Icerik_IzlenenDakika",
                table: "Icerik",
                sql: "\"IzlenenDakika\" IS NULL OR (\"IzlenenDakika\" >= 0 AND (\"IzlenenDakika\" = 0 OR (\"SureDakika\" IS NOT NULL AND \"IzlenenDakika\" <= \"SureDakika\")))");

            // Mevcut Film kayıtlarında NULL kalmasını önle (EF Core int property NULL okuyamaz);
            // Durumu Tamamlandı ve süresi kayıtlı filmlerde IzlenenDakika = SureDakika yap.
            migrationBuilder.Sql("""
                UPDATE "Icerik"
                SET "IzlenenDakika" = CASE
                    WHEN "Durum" = 2 AND "SureDakika" IS NOT NULL AND "SureDakika" > 0 THEN "SureDakika"
                    ELSE 0
                END
                WHERE "IcerikTipi" = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Icerik_IzlenenDakika",
                table: "Icerik");

            migrationBuilder.DropColumn(
                name: "IzlenenDakika",
                table: "Icerik");
        }
    }
}
