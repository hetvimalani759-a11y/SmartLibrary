using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartLibrary.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthorRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remove existing foreign keys temporarily
            migrationBuilder.DropForeignKey(
                name: "FK_Books_Categories_CategoryId",
                table: "Books");

            migrationBuilder.DropForeignKey(
                name: "FK_Issues_Books_BookId",
                table: "Issues");

            migrationBuilder.DropForeignKey(
                name: "FK_Issues_LibraryUsers_LibraryUserId",
                table: "Issues");


            // ==========================================
            // ADD AuthorId AS NULLABLE TEMPORARILY
            // ==========================================

            migrationBuilder.AddColumn<int>(
                name: "AuthorId",
                table: "Books",
                type: "int",
                nullable: true);


            // ==========================================
            // COPY OLD Author NAME -> AuthorId
            // ==========================================

            migrationBuilder.Sql(@"
        UPDATE Books
        SET Books.AuthorId = Authors.AuthorId
        FROM Books
        INNER JOIN Authors
            ON LTRIM(RTRIM(Books.Author)) =
               LTRIM(RTRIM(Authors.Name))
    ");


            // ==========================================
            // REMOVE OLD Author COLUMN
            // ==========================================

            migrationBuilder.DropColumn(
                name: "Author",
                table: "Books");


            // ==========================================
            // DESCRIPTION
            // ==========================================

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Books",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);


            // ==========================================
            // COVER IMAGE
            // ==========================================

            migrationBuilder.AlterColumn<string>(
                name: "CoverImage",
                table: "Books",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);


            // ==========================================
            // MAKE AuthorId REQUIRED
            // ==========================================

            migrationBuilder.AlterColumn<int>(
                name: "AuthorId",
                table: "Books",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);


            // ==========================================
            // INDEXES
            // ==========================================

            migrationBuilder.CreateIndex(
                name: "IX_Books_AuthorId",
                table: "Books",
                column: "AuthorId");


            migrationBuilder.CreateIndex(
                name: "IX_LibraryUsers_Email",
                table: "LibraryUsers",
                column: "Email",
                unique: true);


            migrationBuilder.CreateIndex(
                name: "IX_LibraryUsers_Username",
                table: "LibraryUsers",
                column: "Username",
                unique: true);


            // ==========================================
            // AUTHOR FOREIGN KEY
            // ==========================================

            migrationBuilder.AddForeignKey(
                name: "FK_Books_Authors_AuthorId",
                table: "Books",
                column: "AuthorId",
                principalTable: "Authors",
                principalColumn: "AuthorId",
                onDelete: ReferentialAction.Cascade);


            // ==========================================
            // CATEGORY FOREIGN KEY
            // ==========================================

            migrationBuilder.AddForeignKey(
                name: "FK_Books_Categories_CategoryId",
                table: "Books",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Restrict);


            // ==========================================
            // ISSUE -> BOOK
            // ==========================================

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_Books_BookId",
                table: "Issues",
                column: "BookId",
                principalTable: "Books",
                principalColumn: "BookId",
                onDelete: ReferentialAction.Restrict);


            // ==========================================
            // ISSUE -> USER
            // ==========================================

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_LibraryUsers_LibraryUserId",
                table: "Issues",
                column: "LibraryUserId",
                principalTable: "LibraryUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Books_Authors_AuthorId",
                table: "Books");

            migrationBuilder.DropForeignKey(
                name: "FK_Books_Categories_CategoryId",
                table: "Books");

            migrationBuilder.DropForeignKey(
                name: "FK_Issues_Books_BookId",
                table: "Issues");

            migrationBuilder.DropForeignKey(
                name: "FK_Issues_LibraryUsers_LibraryUserId",
                table: "Issues");

            migrationBuilder.DropIndex(
                name: "IX_LibraryUsers_Email",
                table: "LibraryUsers");

            migrationBuilder.DropIndex(
                name: "IX_LibraryUsers_Username",
                table: "LibraryUsers");

            migrationBuilder.DropIndex(
                name: "IX_Books_AuthorId",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "AuthorId",
                table: "Books");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Books",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CoverImage",
                table: "Books",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Author",
                table: "Books",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddForeignKey(
                name: "FK_Books_Categories_CategoryId",
                table: "Books",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_Books_BookId",
                table: "Issues",
                column: "BookId",
                principalTable: "Books",
                principalColumn: "BookId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_LibraryUsers_LibraryUserId",
                table: "Issues",
                column: "LibraryUserId",
                principalTable: "LibraryUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
