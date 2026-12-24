using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymManagementSystem.DAL.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMemberTrainerUserLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Guarded so this migration also applies to a database that already has these
            // columns, indexes or keys (for example a database whose schema was created
            // before this migration existed, or one restored without its history rows).
            // On a clean database the guards are no-ops and the statements run as written.
            migrationBuilder.Sql(@"
IF COL_LENGTH('Trainers','ApplicationUserId') IS NULL
    ALTER TABLE [Trainers] ADD [ApplicationUserId] nvarchar(450) NULL;
");

            migrationBuilder.Sql(@"
IF COL_LENGTH('Members','ApplicationUserId') IS NULL
    ALTER TABLE [Members] ADD [ApplicationUserId] nvarchar(450) NULL;
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Trainers_ApplicationUserId' AND object_id = OBJECT_ID('Trainers'))
    CREATE UNIQUE INDEX [IX_Trainers_ApplicationUserId] ON [Trainers] ([ApplicationUserId]) WHERE [ApplicationUserId] IS NOT NULL;
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Members_ApplicationUserId' AND object_id = OBJECT_ID('Members'))
    CREATE UNIQUE INDEX [IX_Members_ApplicationUserId] ON [Members] ([ApplicationUserId]) WHERE [ApplicationUserId] IS NOT NULL;
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Members_AspNetUsers_ApplicationUserId')
    ALTER TABLE [Members] ADD CONSTRAINT [FK_Members_AspNetUsers_ApplicationUserId] FOREIGN KEY ([ApplicationUserId]) REFERENCES [AspNetUsers] ([Id]);
");

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Trainers_AspNetUsers_ApplicationUserId')
    ALTER TABLE [Trainers] ADD CONSTRAINT [FK_Trainers_AspNetUsers_ApplicationUserId] FOREIGN KEY ([ApplicationUserId]) REFERENCES [AspNetUsers] ([Id]);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Members_AspNetUsers_ApplicationUserId",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Trainers_AspNetUsers_ApplicationUserId",
                table: "Trainers");

            migrationBuilder.DropIndex(
                name: "IX_Trainers_ApplicationUserId",
                table: "Trainers");

            migrationBuilder.DropIndex(
                name: "IX_Members_ApplicationUserId",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId",
                table: "Trainers");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId",
                table: "Members");
        }
    }
}
