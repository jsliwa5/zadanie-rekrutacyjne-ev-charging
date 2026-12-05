using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvCharging.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "chargers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    district = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    latitude = table.Column<double>(type: "double precision", nullable: false),
                    longitude = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chargers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "energy_mix_sync_state",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    last_successful_sync_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_attempt_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_energy_mix_sync_state", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "generation_mix_slots",
                columns: table => new
                {
                    from_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    to_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    biomass = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    coal = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    imports = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    gas = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    nuclear = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    other = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    hydro = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    solar = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    wind = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    clean_energy_percent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_generation_mix_slots", x => x.from_utc);
                });

            migrationBuilder.CreateTable(
                name: "reservations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    charger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    duration_hours = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cancelled_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reservations", x => x.id);
                    table.CheckConstraint("ck_reservations_duration_hours", "duration_hours BETWEEN 1 AND 6");
                    table.CheckConstraint("ck_reservations_end_after_start", "end_utc > start_utc");
                    table.ForeignKey(
                        name: "FK_reservations_chargers_charger_id",
                        column: x => x.charger_id,
                        principalTable: "chargers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_reservations_active_charger_time",
                table: "reservations",
                columns: new[] { "charger_id", "start_utc", "end_utc" },
                filter: "status = 'Active'");

            migrationBuilder.Sql("""
                ALTER TABLE reservations
                ADD CONSTRAINT ex_reservations_no_overlap
                EXCLUDE USING gist (
                    charger_id WITH =,
                    tstzrange(start_utc, end_utc, '[)') WITH &&
                ) WHERE (status = 'Active');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "energy_mix_sync_state");

            migrationBuilder.DropTable(
                name: "generation_mix_slots");

            migrationBuilder.Sql("""
                ALTER TABLE reservations
                DROP CONSTRAINT IF EXISTS ex_reservations_no_overlap;
                """);

            migrationBuilder.DropTable(
                name: "reservations");

            migrationBuilder.DropTable(
                name: "chargers");
        }
    }
}
