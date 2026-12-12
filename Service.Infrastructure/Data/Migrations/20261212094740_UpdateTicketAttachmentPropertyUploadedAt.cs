using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceDesk.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261212094740_UpdateTicketAttachmentPropertyUploadedAt : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "UploadeAt",
            table: "TicketAttachments",
            newName: "UploadedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "UploadedAt",
            table: "TicketAttachments",
            newName: "UploadeAt");
    }
}
