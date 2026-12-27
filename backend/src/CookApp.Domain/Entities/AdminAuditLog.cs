using System.Text.Json;

namespace CookApp.Domain.Entities;

/// <summary>Запись журнала действий администратора.</summary>
public sealed class AdminAuditLog
{
    /// <summary>Создаёт запись о действии над указанным объектом и проверяет формат JSON.</summary>
    public AdminAuditLog(Guid adminId, string action, string entityType, Guid entityId, string detailsJson)
    {
        AdminId = Guard.Id(adminId);
        Action = Guard.Required(action);
        EntityType = Guard.Required(entityType);
        EntityId = Guard.Id(entityId);
        using var details = JsonDocument.Parse(detailsJson);
        DetailsJson = details.RootElement.GetRawText();
    }

    /// <summary>Идентификатор записи журнала.</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Идентификатор администратора, выполнившего действие.</summary>
    public Guid AdminId { get; private set; }

    /// <summary>Название выполненного действия, например скрытие рецепта.</summary>
    public string Action { get; private set; }

    /// <summary>Тип объекта, над которым выполнено действие.</summary>
    public string EntityType { get; private set; }

    /// <summary>Идентификатор объекта, над которым выполнено действие.</summary>
    public Guid EntityId { get; private set; }

    /// <summary>Дополнительные сведения о действии в формате JSON.</summary>
    public string DetailsJson { get; private set; }

    /// <summary>Дата и время создания записи в UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
}
