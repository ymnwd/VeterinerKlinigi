using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikCalismaSaatleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KlinikCalismaSaatleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Gun = table.Column<int>(type: "INTEGER", nullable: false),
                    Acilis = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    Kapanis = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    KapaliMi = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KlinikCalismaSaatleri", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KlinikCalismaSaatleri_Gun",
                table: "KlinikCalismaSaatleri",
                column: "Gun",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KlinikCalismaSaatleri");
        }
    }
}
