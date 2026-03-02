namespace OrchestratorService.Dtos;

/// <summary>
/// Результат поиска от внешнего сервиса
/// </summary>
public class SearchResultDto
{
    /// <summary>
    /// Уникальный идентификатор документа
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// Заголовок документа
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Фрагмент документа с подсветкой совпадений
    /// </summary>
    public string Excerpt { get; set; }

    /// <summary>
    /// Релевантность документа (от 0 до 1)
    /// </summary>
    public double Score { get; set; }

    /// <summary>
    /// Идентификатор источника, из которого получен документ
    /// </summary>
    public string SourceId { get; set; }

    /// <summary>
    /// Время индексации документа
    /// </summary>
    public DateTime IndexedAt { get; set; }
}
