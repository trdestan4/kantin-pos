namespace KantinPOS.Domain.Catalog;

public sealed class Category
{
    public const int NameMaxLength = 120;
    private Category() { Name = NormalizedName = string.Empty; }
    public Category(string name, string? description, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        Rename(name, description, now);
        IsActive = true;
        CreatedAtUtc = now;
    }
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string NormalizedName { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public void Rename(string name, string? description, DateTimeOffset now)
    {
        var trimmed = ValidateName(name);
        Name = trimmed;
        NormalizedName = trimmed.ToUpperInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        UpdatedAtUtc = now;
    }
    public void Activate(DateTimeOffset now) { IsActive = true; UpdatedAtUtc = now; }
    public void Deactivate(DateTimeOffset now) { IsActive = false; UpdatedAtUtc = now; }
    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Category name is required.", nameof(name));
        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength) throw new ArgumentException($"Category name max length is {NameMaxLength}.", nameof(name));
        return trimmed;
    }
}
