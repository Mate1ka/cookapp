using System.Text.Json;

namespace CookApp.Domain.Entities;

public sealed class AdminAuditLog
{
    public AdminAuditLog(Guid adminId, string action, string entityType, Guid entityId, string detailsJson)
    {
        AdminId = Guard.Id(adminId);
        Action = Guard.Required(action);
        EntityType = Guard.Required(entityType);
        EntityId = Guard.Id(entityId);
        using var details = JsonDocument.Parse(detailsJson);
        DetailsJson = details.RootElement.GetRawText();
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AdminId { get; private set; }
    public string Action { get; private set; }
    public string EntityType { get; private set; }
    public Guid EntityId { get; private set; }
    public string DetailsJson { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
}
