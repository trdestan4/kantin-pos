using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KantinPOS.Infrastructure.Persistence.Migrations;

[DbContext(typeof(KantinPosDbContext))]
[Migration("20260705000000_Phase2InventoryCore")]
public partial class Phase2InventoryCore : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                Name = table.Column<string>(maxLength: 120, nullable: false),
                NormalizedName = table.Column<string>(maxLength: 120, nullable: false),
                Description = table.Column<string>(maxLength: 1000, nullable: true),
                IsActive = table.Column<bool>(nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Categories", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                CategoryId = table.Column<Guid>(nullable: true),
                Sku = table.Column<string>(maxLength: 64, nullable: true),
                NormalizedSku = table.Column<string>(maxLength: 64, nullable: true),
                Name = table.Column<string>(maxLength: 180, nullable: false),
                NormalizedName = table.Column<string>(maxLength: 180, nullable: false),
                Description = table.Column<string>(maxLength: 2000, nullable: true),
                PurchasePrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                SalePrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                Currency = table.Column<string>(maxLength: 3, nullable: false),
                TaxRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                IsActive = table.Column<bool>(nullable: false),
                AllowNegativeStock = table.Column<bool>(nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.Id);
                table.ForeignKey("FK_Products_Categories_CategoryId", x => x.CategoryId, "Categories", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockIntakes",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                Status = table.Column<string>(maxLength: 30, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                ConfirmedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                CancelledAtUtc = table.Column<DateTimeOffset>(nullable: true),
                ReferenceNumber = table.Column<string>(maxLength: 80, nullable: true),
                Notes = table.Column<string>(maxLength: 2000, nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_StockIntakes", x => x.Id));

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                Action = table.Column<string>(maxLength: 80, nullable: false),
                EntityType = table.Column<string>(maxLength: 80, nullable: false),
                EntityId = table.Column<Guid>(nullable: true),
                ReferenceId = table.Column<Guid>(nullable: true),
                DetailsJson = table.Column<string>(type: "jsonb", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                UserId = table.Column<Guid>(nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_AuditLogs", x => x.Id));

        migrationBuilder.CreateTable(
            name: "ProductBarcodes",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                ProductId = table.Column<Guid>(nullable: false),
                Barcode = table.Column<string>(maxLength: 128, nullable: false),
                IsPrimary = table.Column<bool>(nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductBarcodes", x => x.Id);
                table.ForeignKey("FK_ProductBarcodes_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "InventoryLevels",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                ProductId = table.Column<Guid>(nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InventoryLevels", x => x.Id);
                table.ForeignKey("FK_InventoryLevels_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockMovements",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                ProductId = table.Column<Guid>(nullable: false),
                MovementType = table.Column<string>(maxLength: 40, nullable: false),
                QuantityDelta = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                QuantityBefore = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                QuantityAfter = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                ReferenceType = table.Column<string>(maxLength: 80, nullable: false),
                ReferenceId = table.Column<Guid>(nullable: false),
                Reason = table.Column<string>(maxLength: 500, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                CreatedByUserId = table.Column<Guid>(nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockMovements", x => x.Id);
                table.ForeignKey("FK_StockMovements_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockIntakeLines",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                StockIntakeId = table.Column<Guid>(nullable: false),
                ProductId = table.Column<Guid>(nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockIntakeLines", x => x.Id);
                table.ForeignKey("FK_StockIntakeLines_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_StockIntakeLines_StockIntakes_StockIntakeId", x => x.StockIntakeId, "StockIntakes", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_Categories_NormalizedName", "Categories", "NormalizedName", unique: true, filter: "\"IsActive\" = true");
        migrationBuilder.CreateIndex("IX_Products_CategoryId", "Products", "CategoryId");
        migrationBuilder.CreateIndex("IX_Products_NormalizedName", "Products", "NormalizedName");
        migrationBuilder.CreateIndex("IX_Products_NormalizedSku", "Products", "NormalizedSku", unique: true, filter: "\"NormalizedSku\" IS NOT NULL");
        migrationBuilder.CreateIndex("IX_ProductBarcodes_Barcode", "ProductBarcodes", "Barcode", unique: true);
        migrationBuilder.CreateIndex("IX_ProductBarcodes_ProductId", "ProductBarcodes", "ProductId", unique: true, filter: "\"IsPrimary\" = true");
        migrationBuilder.CreateIndex("IX_InventoryLevels_ProductId", "InventoryLevels", "ProductId", unique: true);
        migrationBuilder.CreateIndex("IX_StockMovements_ProductId", "StockMovements", "ProductId");
        migrationBuilder.CreateIndex("IX_StockMovements_ReferenceType_ReferenceId", "StockMovements", new[] { "ReferenceType", "ReferenceId" });
        migrationBuilder.CreateIndex("IX_StockIntakeLines_ProductId", "StockIntakeLines", "ProductId");
        migrationBuilder.CreateIndex("IX_StockIntakeLines_StockIntakeId_ProductId", "StockIntakeLines", new[] { "StockIntakeId", "ProductId" }, unique: true);
        migrationBuilder.CreateIndex("IX_AuditLogs_CreatedAtUtc", "AuditLogs", "CreatedAtUtc");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("AuditLogs");
        migrationBuilder.DropTable("StockIntakeLines");
        migrationBuilder.DropTable("StockMovements");
        migrationBuilder.DropTable("InventoryLevels");
        migrationBuilder.DropTable("ProductBarcodes");
        migrationBuilder.DropTable("StockIntakes");
        migrationBuilder.DropTable("Products");
        migrationBuilder.DropTable("Categories");
    }
}
