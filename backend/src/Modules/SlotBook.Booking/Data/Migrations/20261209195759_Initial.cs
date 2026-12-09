using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SlotBook.Booking.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "booking");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "bookings",
                schema: "booking",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ResourceName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LocationName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Start = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    End = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bookings", x => x.Id);
                    table.CheckConstraint("ck_bookings_end_after_start", "\"End\" > \"Start\"");
                });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_ResourceId_Start",
                schema: "booking",
                table: "bookings",
                columns: new[] { "ResourceId", "Start" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_UserId_Start",
                schema: "booking",
                table: "bookings",
                columns: new[] { "UserId", "Start" });

            // Заборона перетину активних бронювань одного ресурсу на рівні БД.
            // btree_gist потрібен, щоб в одному GiST-індексі поєднати "=" для uuid і "&&" для діапазону часу.
            migrationBuilder.Sql("""
                ALTER TABLE booking.bookings
                ADD CONSTRAINT ex_bookings_no_overlap
                EXCLUDE USING gist (
                    "ResourceId" WITH =,
                    tstzrange("Start", "End", '[)') WITH &&
                ) WHERE ("Status" = 'Active');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bookings",
                schema: "booking");
        }
    }
}
