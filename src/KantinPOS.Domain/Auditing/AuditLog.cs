namespace KantinPOS.Domain.Auditing;
public sealed class AuditLog
{
    private AuditLog() { Action = EntityType = string.Empty; }
    public AuditLog(string action, string entityType, Guid? entityId, Guid? referenceId, string? detailsJson, DateTimeOffset now)
    { Id = Guid.NewGuid(); Action = action; EntityType = entityType; EntityId = entityId; ReferenceId = referenceId; DetailsJson = detailsJson; CreatedAtUtc = now; }
    public Guid Id { get; private set; } public string Action { get; private set; } public string EntityType { get; private set; } public Guid? EntityId { get; private set; } public Guid? ReferenceId { get; private set; } public string? DetailsJson { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; } public Guid? UserId { get; private set; }
}
