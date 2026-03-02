namespace OrchestratorService.Dtos;

/// <summary>
/// Результат отправки задачи во внешний поисковый движок
/// </summary>
public class IndexingResult
{
    /// <summary>
    /// Идентификатор задачи во внешнем сервисе
    /// </summary>
    public string JobId { get; set; }
    
    /// <summary>
    /// Статус задачи во внешнем сервисе
    /// </summary>
    public JobStatus Status { get; set; }
    
    /// <summary>
    /// Предполагаемое время выполнения в секундах
    /// </summary>
    public int EstimatedTimeSeconds { get; set; }
}
