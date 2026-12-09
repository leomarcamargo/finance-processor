using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinanceProcessor.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261208155344_AddFileLifecycleAndIdempotency : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Transactions_FileUploadId",
            schema: "domain",
            table: "Transactions");

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "ModifiedAt",
            schema: "domain",
            table: "Transactions",
            type: "datetimeoffset",
            nullable: true,
            oldClrType: typeof(DateTime),
            oldType: "datetime2",
            oldNullable: true);

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "CreatedAt",
            schema: "domain",
            table: "Transactions",
            type: "datetimeoffset",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "datetime2");

        migrationBuilder.AddColumn<int>(
            name: "LineNumber",
            schema: "domain",
            table: "Transactions",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "UploadedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetimeoffset",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "datetime2");

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "ModifiedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetimeoffset",
            nullable: true,
            oldClrType: typeof(DateTime),
            oldType: "datetime2",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "FileHash",
            schema: "domain",
            table: "FileUploads",
            type: "char(64)",
            unicode: false,
            fixedLength: true,
            maxLength: 64,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "nvarchar(128)",
            oldMaxLength: 128,
            oldNullable: true);

        migrationBuilder.AlterColumn<DateTimeOffset>(
            name: "CreatedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetimeoffset",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "datetime2");

        migrationBuilder.AddColumn<string>(
            name: "CorrelationId",
            schema: "domain",
            table: "FileUploads",
            type: "varchar(100)",
            unicode: false,
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FailureReason",
            schema: "domain",
            table: "FileUploads",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "NetAmount",
            schema: "domain",
            table: "FileUploads",
            type: "decimal(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ProcessedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PublishedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<byte[]>(
            name: "RowVersion",
            schema: "domain",
            table: "FileUploads",
            type: "rowversion",
            rowVersion: true,
            nullable: false,
            defaultValue: new byte[0]);

        migrationBuilder.AddColumn<string>(
            name: "Status",
            schema: "domain",
            table: "FileUploads",
            type: "varchar(20)",
            unicode: false,
            maxLength: 20,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<int>(
            name: "TransactionCount",
            schema: "domain",
            table: "FileUploads",
            type: "int",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_Date_Time_Id",
            schema: "domain",
            table: "Transactions",
            columns: new[] { "Date", "Time", "Id" },
            descending: new bool[0]);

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

        migrationBuilder.CreateIndex(
            name: "IX_FileUploads_Unpublished",
            schema: "domain",
            table: "FileUploads",
            column: "UploadedAt",
            filter: "[PublishedAt] IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Transactions_Date_Time_Id",
            schema: "domain",
            table: "Transactions");

        migrationBuilder.DropIndex(
            name: "IX_Transactions_FileUploadId_LineNumber",
            schema: "domain",
            table: "Transactions");

        migrationBuilder.DropIndex(
            name: "IX_FileUploads_FileHash",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropIndex(
            name: "IX_FileUploads_Unpublished",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "LineNumber",
            schema: "domain",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "CorrelationId",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "FailureReason",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "NetAmount",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "ProcessedAt",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "PublishedAt",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "RowVersion",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "Status",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.DropColumn(
            name: "TransactionCount",
            schema: "domain",
            table: "FileUploads");

        migrationBuilder.AlterColumn<DateTime>(
            name: "ModifiedAt",
            schema: "domain",
            table: "Transactions",
            type: "datetime2",
            nullable: true,
            oldClrType: typeof(DateTimeOffset),
            oldType: "datetimeoffset",
            oldNullable: true);

        migrationBuilder.AlterColumn<DateTime>(
            name: "CreatedAt",
            schema: "domain",
            table: "Transactions",
            type: "datetime2",
            nullable: false,
            oldClrType: typeof(DateTimeOffset),
            oldType: "datetimeoffset");

        migrationBuilder.AlterColumn<DateTime>(
            name: "UploadedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetime2",
            nullable: false,
            oldClrType: typeof(DateTimeOffset),
            oldType: "datetimeoffset");

        migrationBuilder.AlterColumn<DateTime>(
            name: "ModifiedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetime2",
            nullable: true,
            oldClrType: typeof(DateTimeOffset),
            oldType: "datetimeoffset",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "FileHash",
            schema: "domain",
            table: "FileUploads",
            type: "nvarchar(128)",
            maxLength: 128,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "char(64)",
            oldUnicode: false,
            oldFixedLength: true,
            oldMaxLength: 64);

        migrationBuilder.AlterColumn<DateTime>(
            name: "CreatedAt",
            schema: "domain",
            table: "FileUploads",
            type: "datetime2",
            nullable: false,
            oldClrType: typeof(DateTimeOffset),
            oldType: "datetimeoffset");

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_FileUploadId",
            schema: "domain",
            table: "Transactions",
            column: "FileUploadId");
    }
}
