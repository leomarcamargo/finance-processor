using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinanceProcessor.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261208155846_IgnoreDeletedRowsInUniqueIndexes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Transactions_FileUploadId_LineNumber",
            schema: "domain",
            table: "Transactions");

        migrationBuilder.DropIndex(
            name: "IX_FileUploads_FileHash",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_FileUploadId_LineNumber",
            schema: "domain",
            table: "Transactions",
            columns: new[] { "FileUploadId", "LineNumber" },
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_FileUploads_FileHash",
            schema: "domain",
            table: "FileUploads",
            column: "FileHash",
            unique: true,
            filter: "[IsDeleted] = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Transactions_FileUploadId_LineNumber",
            schema: "domain",
            table: "Transactions");

        migrationBuilder.DropIndex(
            name: "IX_FileUploads_FileHash",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_FileUploadId_LineNumber",
            schema: "domain",
            table: "Transactions",
            columns: new[] { "FileUploadId", "LineNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FileUploads_FileHash",
            schema: "domain",
            table: "FileUploads",
            column: "FileHash",
            unique: true);
    }
}
