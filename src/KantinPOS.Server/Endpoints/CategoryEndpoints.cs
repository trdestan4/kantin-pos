using KantinPOS.Contracts.Catalog;
using KantinPOS.Domain.Auditing;
using KantinPOS.Domain.Catalog;
using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KantinPOS.Server.Endpoints;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/categories");
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        return app;
    }

    private static async Task<IReadOnlyList<CategoryDto>> ListAsync(KantinPosDbContext db, CancellationToken ct)
        => await db.Categories.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new CategoryDto(x.Id, x.Name, x.Description, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc))
            .ToListAsync(ct);

    private static async Task<IResult> GetAsync(Guid id, KantinPosDbContext db, CancellationToken ct)
    {
        var category = await db.Categories.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CategoryDto(x.Id, x.Name, x.Description, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc))
            .SingleOrDefaultAsync(ct);

        return category is null
            ? ApiResults.NotFound("CategoryNotFound", "Category not found.")
            : Results.Ok(category);
    }

    private static async Task<IResult> CreateAsync(CreateCategoryRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            var category = new Category(request.Name, request.Description, now);
            db.Categories.Add(category);
            db.AuditLogs.Add(new AuditLog("CategoryCreated", "Category", category.Id, null, "{}", now));
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/categories/{category.Id}", ToDto(category));
        }
        catch (DbUpdateException ex) when (ApiResults.IsUniqueViolation(ex))
        {
            return ApiResults.Conflict("DuplicateCategory", "An active category with this name already exists.");
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            return ApiResults.FromValidationException(ex);
        }
    }

    private static async Task<IResult> UpdateAsync(Guid id, UpdateCategoryRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct);
        if (category is null)
        {
            return ApiResults.NotFound("CategoryNotFound", "Category not found.");
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            category.Rename(request.Name, request.Description, now);
            if (request.IsActive)
            {
                category.Activate(now);
            }
            else
            {
                category.Deactivate(now);
            }

            db.AuditLogs.Add(new AuditLog("CategoryUpdated", "Category", category.Id, null, "{}", now));
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToDto(category));
        }
        catch (DbUpdateException ex) when (ApiResults.IsUniqueViolation(ex))
        {
            return ApiResults.Conflict("DuplicateCategory", "An active category with this name already exists.");
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            return ApiResults.FromValidationException(ex);
        }
    }

    private static CategoryDto ToDto(Category category)
        => new(category.Id, category.Name, category.Description, category.IsActive, category.CreatedAtUtc, category.UpdatedAtUtc);
}
