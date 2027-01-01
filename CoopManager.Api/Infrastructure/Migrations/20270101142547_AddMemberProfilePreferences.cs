using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoopManager.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMemberProfilePreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AvatarStyle",
                table: "members",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "members",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "GBP");

            migrationBuilder.CreateTable(
                name: "member_avatars",
                columns: table => new
                {
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImageData = table.Column<byte[]>(type: "bytea", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_avatars", x => x.MemberId);
                    table.CheckConstraint("CK_member_avatars_image", "octet_length(\"ImageData\") BETWEEN 1 AND 2097152 AND \"ContentType\" IN ('image/png', 'image/jpeg', 'image/webp')");
                    table.ForeignKey(
                        name: "FK_member_avatars_members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_members_avatar_style",
                table: "members",
                sql: "\"AvatarStyle\" BETWEEN 0 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_members_currency_code",
                table: "members",
                sql: "\"CurrencyCode\" IN ('GBP', 'USD', 'EUR', 'NGN', 'CAD', 'AUD')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "member_avatars");

            migrationBuilder.DropCheckConstraint(
                name: "CK_members_avatar_style",
                table: "members");

            migrationBuilder.DropCheckConstraint(
                name: "CK_members_currency_code",
                table: "members");

            migrationBuilder.DropColumn(
                name: "AvatarStyle",
                table: "members");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "members");
        }
    }
}
