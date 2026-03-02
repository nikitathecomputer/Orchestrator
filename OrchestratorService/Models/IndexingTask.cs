namespace OrchestratorService.Models;

/// <summary>
/// Модель задачи индексации для хранения мета-информации.
/// Содержит все данные о процессе индексации источника.
/// </summary>
public class IndexingTask
{
    /// <summary>
    /// Уникальный идентификатор задачи в системе оркестратора
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Идентификатор источника данных (например, "documents-2024")
    /// Используется для обеспечения идемпотентности
    /// </summary>
    public string SourceId { get; set; }

    /// <summary>
    /// Путь к источнику данных (файловая система, S3, и т.д.)
    /// </summary>
    public string SourcePath { get; set; }

    /// <summary>
    /// Текущий статус задачи индексации
    /// </summary>
    public TaskStatus Status { get; set; }

    /// <summary>
    /// Время создания задачи
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Время начала обработки задачи
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// Время завершения задачи (успешно или с ошибкой)
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Сообщение об ошибке, если задача завершилась с ошибкой
    /// </summary>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Количество попыток выполнения задачи
    /// Используется для ограничения количества повторных попыток
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Дополнительные метаданные задачи (например, ID задачи во внешнем сервисе)
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; }
}

/// <summary>
/// Возможные статусы задачи в оркестраторе
/// </summary>
public enum TaskStatus
{
    /// <summary>
    /// Ожидает обработки
    /// </summary>
    Pending,
    /// <summary>
    /// В процессе выполнения
    /// </summary>
    Processing,
    /// <summary>
    /// Успешно завершена
    /// </summary>
    Completed,
    /// <summary>
    /// Завершилась с ошибкой
    /// </summary>
    Failed,
    /// <summary>
    /// Отменена пользователем
    /// </summary>
    Cancelled
}
