namespace OrchestratorService.Dtos;

/// <summary>
/// Возможные статусы задачи во внешнем сервисе
/// </summary>
public enum JobStatus
{
    /// <summary>
    /// Ожидает выполнения
    /// </summary>
    Pending,
    
    /// <summary>
    /// Выполняется
    /// </summary>
    Running,

    /// <summary>
    /// Успешно завершена
    /// </summary>
    Completed,

    /// <summary>
    /// Завершилась с ошибкой
    /// </summary>
    Failed,

    /// <summary>
    /// Отменена
    /// </summary>
    Cancelled
}