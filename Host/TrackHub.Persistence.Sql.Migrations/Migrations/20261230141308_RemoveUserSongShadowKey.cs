using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrackHub.Persistence.Sql.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUserSongShadowKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_user_songs_users_UserId1",
                table: "user_songs");

            migrationBuilder.DropIndex(
                name: "IX_user_songs_UserId1",
                table: "user_songs");

            migrationBuilder.DropColumn(
                name: "UserId1",
                table: "user_songs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UserId1",
                table: "user_songs",
                type: "nvarchar(128)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_songs_UserId1",
                table: "user_songs",
                column: "UserId1");

            migrationBuilder.AddForeignKey(
                name: "FK_user_songs_users_UserId1",
                table: "user_songs",
                column: "UserId1",
                principalTable: "users",
                principalColumn: "id");
        }
    }
}
