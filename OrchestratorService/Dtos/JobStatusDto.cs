namespace OrchestratorService.Dtos;

/// <summary>
/// Статус задачи во внешнем сервисе
/// </summary>
public class JobStatusDto
{
    /// <summary>
    /// Идентификатор задачи
    /// </summary>
    public string Id { get; set; }
    
    /// <summary>
    /// Текущее состояние задачи
    /// </summary>
    public JobStatus State { get; set; }
}