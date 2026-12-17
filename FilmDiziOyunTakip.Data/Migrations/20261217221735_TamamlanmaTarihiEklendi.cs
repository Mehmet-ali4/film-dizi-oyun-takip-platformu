using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FilmDiziOyunTakip.Data.Migrations
{
    /// <inheritdoc />
    public partial class TamamlanmaTarihiEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "TamamlanmaTarihi",
                table: "Icerik",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TamamlanmaTarihi",
                table: "Icerik");
        }
    }
}
