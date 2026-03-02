using System.ComponentModel.DataAnnotations;

namespace OrchestratorService.Dtos;

/// <summary>
/// Запрос на запуск индексации
/// </summary>
public class StartIndexingRequest
{
    /// <summary>
    /// Уникальный идентификатор источника данных
    /// </summary>
    [Required]
    public string SourceId { get; set; }
    
    /// <summary>
    /// Путь к источнику данных
    /// </summary>
    [Required]
    public string SourcePath { get; set; }
}
