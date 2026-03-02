namespace OrchestratorService.Models;

/// <summary>
/// Ответ на поисковый запрос
/// </summary>
public class SearchResponse
{
    /// <summary>
    /// Список найденных документов
    /// </summary>
    public List<SearchResult> Results { get; set; }
    
    /// <summary>
    /// Общее количество найденных результатов
    /// </summary>
    public int TotalCount { get; set; }
    
    /// <summary>
    /// Время выполнения запроса в миллисекундах
    /// </summary>
    public int QueryTimeMs { get; set; }
}