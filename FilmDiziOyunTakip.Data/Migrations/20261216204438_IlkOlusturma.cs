using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FilmDiziOyunTakip.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlkOlusturma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Icerik",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Baslik = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    YayinYili = table.Column<int>(type: "INTEGER", nullable: true),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    EklenmeTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DisKaynakId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    PosterYolu = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    IcerikTipi = table.Column<int>(type: "INTEGER", nullable: false),
                    SezonSayisi = table.Column<int>(type: "INTEGER", nullable: true),
                    ToplamBolum = table.Column<int>(type: "INTEGER", nullable: true),
                    IzlenenBolum = table.Column<int>(type: "INTEGER", nullable: true),
                    SureDakika = table.Column<int>(type: "INTEGER", nullable: true),
                    HedefSaat = table.Column<double>(type: "REAL", nullable: true),
                    OynananSaat = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Icerik", x => x.Id);
                    table.CheckConstraint("CK_Icerik_IzlenenBolum", "\"IzlenenBolum\" IS NULL OR \"IzlenenBolum\" <= \"ToplamBolum\"");
                });

            migrationBuilder.CreateTable(
                name: "Liste",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Liste", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Platform",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Tip = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Platform", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tur",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tur", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IlerlemeKaydi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IcerikId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Yuzde = table.Column<double>(type: "REAL", nullable: false),
                    Not = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IlerlemeKaydi", x => x.Id);
                    table.CheckConstraint("CK_IlerlemeKaydi_Yuzde", "\"Yuzde\" BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_IlerlemeKaydi_Icerik_IcerikId",
                        column: x => x.IcerikId,
                        principalTable: "Icerik",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Inceleme",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IcerikId = table.Column<int>(type: "INTEGER", nullable: false),
                    Puan = table.Column<int>(type: "INTEGER", nullable: false),
                    Metin = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inceleme", x => x.Id);
                    table.CheckConstraint("CK_Inceleme_Puan", "\"Puan\" BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "FK_Inceleme_Icerik_IcerikId",
                        column: x => x.IcerikId,
                        principalTable: "Icerik",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ListeIcerik",
                columns: table => new
                {
                    ListeId = table.Column<int>(type: "INTEGER", nullable: false),
                    IcerikId = table.Column<int>(type: "INTEGER", nullable: false),
                    EklenmeTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ListeIcerik", x => new { x.ListeId, x.IcerikId });
                    table.ForeignKey(
                        name: "FK_ListeIcerik_Icerik_IcerikId",
                        column: x => x.IcerikId,
                        principalTable: "Icerik",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ListeIcerik_Liste_ListeId",
                        column: x => x.ListeId,
                        principalTable: "Liste",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IcerikPlatform",
                columns: table => new
                {
                    IcerikId = table.Column<int>(type: "INTEGER", nullable: false),
                    PlatformId = table.Column<int>(type: "INTEGER", nullable: false),
                    Fiyat = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: true),
                    Baglanti = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    SonGuncelleme = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IcerikPlatform", x => new { x.IcerikId, x.PlatformId });
                    table.ForeignKey(
                        name: "FK_IcerikPlatform_Icerik_IcerikId",
                        column: x => x.IcerikId,
                        principalTable: "Icerik",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IcerikPlatform_Platform_PlatformId",
                        column: x => x.PlatformId,
                        principalTable: "Platform",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IcerikTur",
                columns: table => new
                {
                    IcerikId = table.Column<int>(type: "INTEGER", nullable: false),
                    TurId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IcerikTur", x => new { x.IcerikId, x.TurId });
                    table.ForeignKey(
                        name: "FK_IcerikTur_Icerik_IcerikId",
                        column: x => x.IcerikId,
                        principalTable: "Icerik",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IcerikTur_Tur_TurId",
                        column: x => x.TurId,
                        principalTable: "Tur",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Platform",
                columns: new[] { "Id", "Ad", "Tip" },
                values: new object[,]
                {
                    { 1, "Netflix", 0 },
                    { 2, "Prime Video", 0 },
                    { 3, "Disney+", 0 },
                    { 4, "HBO Max", 0 },
                    { 5, "Steam", 1 },
                    { 6, "Epic Games", 1 },
                    { 7, "PlayStation", 2 },
                    { 8, "Xbox", 2 }
                });

            migrationBuilder.InsertData(
                table: "Tur",
                columns: new[] { "Id", "Ad" },
                values: new object[,]
                {
                    { 1, "Aksiyon" },
                    { 2, "Komedi" },
                    { 3, "Dram" },
                    { 4, "Bilim Kurgu" },
                    { 5, "Korku" },
                    { 6, "Macera" },
                    { 7, "Animasyon" },
                    { 8, "Belgesel" },
                    { 9, "RPG" },
                    { 10, "Strateji" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Icerik_Baslik",
                table: "Icerik",
                column: "Baslik");

            migrationBuilder.CreateIndex(
                name: "IX_Icerik_DisKaynakId",
                table: "Icerik",
                column: "DisKaynakId");

            migrationBuilder.CreateIndex(
                name: "IX_IcerikPlatform_PlatformId",
                table: "IcerikPlatform",
                column: "PlatformId");

            migrationBuilder.CreateIndex(
                name: "IX_IcerikTur_TurId",
                table: "IcerikTur",
                column: "TurId");

            migrationBuilder.CreateIndex(
                name: "IX_IlerlemeKaydi_IcerikId",
                table: "IlerlemeKaydi",
                column: "IcerikId");

            migrationBuilder.CreateIndex(
                name: "IX_Inceleme_IcerikId",
                table: "Inceleme",
                column: "IcerikId");

            migrationBuilder.CreateIndex(
                name: "IX_ListeIcerik_IcerikId",
                table: "ListeIcerik",
                column: "IcerikId");

            migrationBuilder.CreateIndex(
                name: "IX_Platform_Ad",
                table: "Platform",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tur_Ad",
                table: "Tur",
                column: "Ad",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IcerikPlatform");

            migrationBuilder.DropTable(
                name: "IcerikTur");

            migrationBuilder.DropTable(
                name: "IlerlemeKaydi");

            migrationBuilder.DropTable(
                name: "Inceleme");

            migrationBuilder.DropTable(
                name: "ListeIcerik");

            migrationBuilder.DropTable(
                name: "Platform");

            migrationBuilder.DropTable(
                name: "Tur");

            migrationBuilder.DropTable(
                name: "Icerik");

            migrationBuilder.DropTable(
                name: "Liste");
        }
    }
}
